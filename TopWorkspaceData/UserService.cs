using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace TopWorkspace.Data
{
    public class ServiceException : Exception
    {
        public ServiceException(string message)
            : base(message)
        {
        }
    }

    public class RegisterUserRequest
    {
        public string Login { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Position { get; set; }
        public string? Department { get; set; }
        public string[] Roles { get; set; } = Array.Empty<string>();
    }

    public class UserService
    {
        private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
        private static readonly Regex PhoneRegex = new(@"^\+?[0-9\s\-\(\)]{7,25}$", RegexOptions.Compiled);

        private readonly AppDbContext context;

        public UserService(AppDbContext context)
        {
            this.context = context;
        }

        // Самостоятельная регистрация даёт только роль «Пользователь» (user);
        // остальные роли может назначать только Администратор
        public async Task<User> RegisterAsync(int? actorId, RegisterUserRequest request)
        {
            string[] roleIdentifiers;
            if (actorId == null)
            {
                roleIdentifiers = new[] { "user" };
            }
            else
            {
                await EnsureAnyRoleAsync(actorId.Value, "admin");
                roleIdentifiers = request.Roles;
            }

            return await RegisterCoreAsync(request, roleIdentifiers);
        }

        private async Task<User> RegisterCoreAsync(RegisterUserRequest request, string[] roleIdentifiers)
        {
            string login = (request.Login ?? string.Empty).Trim();
            string fullName = (request.FullName ?? string.Empty).Trim();
            string displayName = string.IsNullOrWhiteSpace(request.DisplayName)
                ? BuildShortDisplayName(fullName)
                : request.DisplayName.Trim();
            string? email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
            string? phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
            string? position = string.IsNullOrWhiteSpace(request.Position) ? null : request.Position.Trim();
            string? department = string.IsNullOrWhiteSpace(request.Department) ? null : request.Department.Trim();

            if (login.Length < 3 || login.Length > 100)
            {
                throw new ServiceException("Логин должен содержать от 3 до 100 символов.");
            }
            if (string.IsNullOrEmpty(request.Password) || request.Password.Length < 6)
            {
                throw new ServiceException("Пароль должен содержать минимум 6 символов.");
            }
            if (fullName.Length == 0 || fullName.Length > 200)
            {
                throw new ServiceException("Укажите ФИО (не более 200 символов).");
            }
            if (email != null && (!EmailRegex.IsMatch(email) || email.Length > 200))
            {
                throw new ServiceException("Некорректный email.");
            }
            if (phone != null && !PhoneRegex.IsMatch(phone))
            {
                throw new ServiceException("Некорректный номер телефона.");
            }
            if (roleIdentifiers == null || roleIdentifiers.Length == 0)
            {
                throw new ServiceException("У пользователя должна быть хотя бы одна роль.");
            }

            if (await context.Users.AnyAsync(u => u.Login == login))
            {
                throw new ServiceException($"Логин «{login}» уже занят.");
            }
            if (email != null && await context.Users.AnyAsync(u => u.Email == email))
            {
                throw new ServiceException($"Email «{email}» уже используется.");
            }

            string now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            User user = new User
            {
                Login = login,
                PasswordHash = PasswordHasher.HashToString(request.Password),
                FullName = fullName,
                DisplayName = displayName,
                Email = email,
                Phone = phone,
                Position = position,
                Department = department,
                Status = AccountStatuses.Active,
                CreatedAt = now,
                UpdatedAt = now
            };

            foreach (string rawRole in roleIdentifiers.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string key = rawRole.Trim();
                Role role = await context.Roles.FirstOrDefaultAsync(r => r.Code == key || r.Name == key)
                    ?? throw new ServiceException($"Роль «{key}» не найдена.");
                user.UserRoles.Add(new UserRole { Role = role, AssignedAt = now });
            }

            context.Users.Add(user);
            await context.SaveChangesAsync();
            return user;
        }

        public async Task<User> AuthenticateAsync(string login, string password)
        {
            string normalizedLogin = (login ?? string.Empty).Trim();
            User? user = await context.Users
                .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                .Include(u => u.TeamMembers).ThenInclude(tm => tm.Team)
                .FirstOrDefaultAsync(u => u.Login == normalizedLogin);

            if (user == null || !PasswordHasher.VerifyString(password ?? string.Empty, user.PasswordHash))
            {
                throw new ServiceException("Неверный логин или пароль.");
            }
            if (user.Status == AccountStatuses.Blocked)
            {
                throw new ServiceException("Учётная запись заблокирована.");
            }

            return user;
        }

        public async Task<User?> GetUserAsync(int userId)
        {
            return await context.Users
                .AsNoTracking()
                .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                .Include(u => u.TeamMembers).ThenInclude(tm => tm.Team)
                .FirstOrDefaultAsync(u => u.Id == userId);
        }

        public async Task ChangePasswordAsync(int userId, string currentPassword, string newPassword)
        {
            User user = await context.Users.FindAsync(userId)
                ?? throw new ServiceException("Пользователь не найден.");

            if (!PasswordHasher.VerifyString(currentPassword ?? string.Empty, user.PasswordHash))
            {
                throw new ServiceException("Неверный текущий пароль.");
            }
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
            {
                throw new ServiceException("Новый пароль должен содержать минимум 6 символов.");
            }
            if (PasswordHasher.VerifyString(newPassword, user.PasswordHash))
            {
                throw new ServiceException("Новый пароль должен отличаться от текущего.");
            }

            user.PasswordHash = PasswordHasher.HashToString(newPassword);
            user.UpdatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            await context.SaveChangesAsync();
        }

        public async Task BlockAsync(int actorId, int userId)
        {
            await EnsureAnyRoleAsync(actorId, "admin");

            if (actorId == userId)
            {
                throw new ServiceException("Нельзя заблокировать собственную учётную запись.");
            }


            User user = await GetUserWithRolesAsync(userId);
            if (user.Status == AccountStatuses.Blocked)
            {
                throw new ServiceException("Учётная запись уже заблокирована.");
            }

            if (user.UserRoles.Any(ur => ur.Role != null && (ur.Role.Code == "admin" || ur.Role.Name == "Администратор")))
            {
                int otherActiveAdmins = await context.Users.CountAsync(u =>
                    u.Id != userId &&
                    u.Status == AccountStatuses.Active &&
                    u.UserRoles.Any(ur => ur.Role != null && (ur.Role.Code == "admin" || ur.Role.Name == "Администратор")));

                if (otherActiveAdmins == 0)
                {
                    throw new ServiceException("Нельзя заблокировать последнего активного администратора.");
                }
            }

            user.Status = AccountStatuses.Blocked;
            user.UpdatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            await context.SaveChangesAsync();
        }

        public async Task RevokeRoleAsync(int actorId, int userId, string roleNameOrCode)
        {
            await EnsureAnyRoleAsync(actorId, "admin");

            User user = await GetUserWithRolesAsync(userId);
            UserRole userRole = user.UserRoles.FirstOrDefault(ur =>
                ur.Role != null &&
                (string.Equals(ur.Role.Code, roleNameOrCode, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(ur.Role.Name, roleNameOrCode, StringComparison.OrdinalIgnoreCase)))
                ?? throw new ServiceException($"У пользователя нет роли «{roleNameOrCode}».");

            if (user.UserRoles.Count <= 1)
            {
                throw new ServiceException("Нельзя снять единственную роль пользователя.");
            }

            if (userRole.Role != null && (userRole.Role.Code == "admin" || userRole.Role.Name == "Администратор"))
            {
                int otherActiveAdmins = await context.Users.CountAsync(u =>
                    u.Id != userId &&
                    u.Status == AccountStatuses.Active &&
                    u.UserRoles.Any(ur => ur.Role != null && (ur.Role.Code == "admin" || ur.Role.Name == "Администратор")));

                if (otherActiveAdmins == 0)
                {
                    throw new ServiceException("Нельзя снять роль «Администратор» у последнего активного администратора.");
                }
            }

            user.UserRoles.Remove(userRole);
            await context.SaveChangesAsync();
        }


        public async Task UnblockAsync(int actorId, int userId)
        {
            await EnsureAnyRoleAsync(actorId, "admin");

            User user = await context.Users.FindAsync(userId)
                ?? throw new ServiceException("Пользователь не найден.");
            if (user.Status == AccountStatuses.Active)
            {
                throw new ServiceException("Учётная запись уже активна.");
            }

            user.Status = AccountStatuses.Active;
            user.UpdatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            await context.SaveChangesAsync();
        }

        public async Task UpdateProfileAsync(int userId, string fullName, string displayName, string? email, string? phone, string? department, string? position)
        {
            User user = await context.Users.FindAsync(userId)
                ?? throw new ServiceException("Пользователь не найден.");

            fullName = (fullName ?? string.Empty).Trim();
            displayName = (displayName ?? string.Empty).Trim();
            email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
            phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
            department = string.IsNullOrWhiteSpace(department) ? null : department.Trim();
            position = string.IsNullOrWhiteSpace(position) ? null : position.Trim();
            if (fullName.Length == 0 || fullName.Length > 200)
            {
                throw new ServiceException("Укажите ФИО (не более 200 символов).");
            }
            if (displayName.Length == 0 || displayName.Length > 100)
            {
                throw new ServiceException("Укажите отображаемое имя (не более 100 символов).");
            }
            if (email != null && (!EmailRegex.IsMatch(email) || email.Length > 200))
            {
                throw new ServiceException("Некорректный email.");
            }
            if (email != null && await context.Users.AnyAsync(u => u.Id != userId && u.Email == email))
            {
                throw new ServiceException($"Email «{email}» уже используется.");
            }
            if (phone != null && !PhoneRegex.IsMatch(phone))
            {
                throw new ServiceException("Некорректный номер телефона.");
            }
            user.FullName = fullName;
            user.DisplayName = displayName;
            user.Email = email;
            user.Phone = phone;
            user.Department = department;
            user.Position = position;
            user.UpdatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            await context.SaveChangesAsync();
        }
        public async Task SetPhotoUrlAsync(int userId, string? photoUrl)
        {
            User user = await context.Users.FindAsync(userId)
            ?? throw new ServiceException("Пользователь не найден.");
            string? cleaned = string.IsNullOrWhiteSpace(photoUrl) ? null : photoUrl.Trim();
            if (cleaned != null && cleaned.Length > 500)
            {
                throw new ServiceException("Путь или ссылка на фото не должны превышать 500 символов.");
            }
            user.PhotoUrl = cleaned;
            user.UpdatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            await context.SaveChangesAsync();
        }
        public async Task AssignRoleAsync(int actorId, int userId, string roleNameOrCode)
        {
            await EnsureAnyRoleAsync(actorId, "admin");
            User user = await context.Users.Include(u => u.UserRoles).FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new ServiceException("Пользователь не найден.");
            Role role = await context.Roles.FirstOrDefaultAsync(r => r.Code == roleNameOrCode || r.Name == roleNameOrCode)
            ?? throw new ServiceException($"Роль «{roleNameOrCode}» не найдена.");
            if (user.UserRoles.Any(ur => ur.RoleId == role.Id))
            {
                throw new ServiceException("Эта роль уже назначена пользователю.");
            }
            user.UserRoles.Add(new UserRole
            {
                UserId = userId,
                RoleId = role.Id,
                AssignedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
            });
            await context.SaveChangesAsync();
        }
        public async Task AddToTeamAsync(int actorId, int teamId, int userId, string? teamRole = null)
        {
            await EnsureAnyRoleAsync(actorId, "admin", "manager");
            if (!await context.Teams.AnyAsync(t => t.Id == teamId))
            {
                throw new ServiceException("Команда не найдена.");
            }
            if (!await context.Users.AnyAsync(u => u.Id == userId))
            {
                throw new ServiceException("Пользователь не найден.");
            }
            if (await context.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.UserId == userId))
            {
                throw new ServiceException("Пользователь уже состоит в этой команде.");
            }
            string normalizedTeamRole = string.IsNullOrWhiteSpace(teamRole) ? "member" : teamRole.Trim();
            if (normalizedTeamRole.Length > 50)
            {
                throw new ServiceException("Роль в команде не должна превышать 50 символов.");
            }
            context.TeamMembers.Add(new TeamMember
            {
                TeamId = teamId,
                UserId = userId,
                TeamRole = normalizedTeamRole,
                JoinedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
            });
            await context.SaveChangesAsync();
        }
        private async Task EnsureAnyRoleAsync(int actorId, params string[] roleCodesOrNames)
        {
            bool allowed = await context.Users.AnyAsync(u =>
            u.Id == actorId &&
            u.Status == AccountStatuses.Active &&
            u.UserRoles.Any(ur => ur.Role != null &&
            (roleCodesOrNames.Contains(ur.Role.Code) || roleCodesOrNames.Contains(ur.Role.Name))));
            if (!allowed)
            {
                throw new ServiceException("Недостаточно прав для выполнения операции.");
            }
        }
        private async Task<User> GetUserWithRolesAsync(int userId)
        {
            return await context.Users
                .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == userId)
                ?? throw new ServiceException("Пользователь не найден.");
        }

        private static string BuildShortDisplayName(string fullName)
        {
            string[] parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && parts[1].Length > 0)
            {
                return $"{parts[1][0]}. {parts[0]}";
            }
            return fullName;
        }

    }
}