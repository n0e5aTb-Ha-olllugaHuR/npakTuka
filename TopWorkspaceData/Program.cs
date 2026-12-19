using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Text;

namespace TopWorkspace.Data
{
    internal class Program
    {
        private static async Task Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            try
            {
                await using WorkspaceAccessContext workspace = new WorkspaceAccessContext();
                await workspace.InitializeAsync();

                if (args.Contains("--demo"))
                {
                    await RunDemoAsync(workspace);
                    return;
                }

                await RunMenuAsync(workspace);
            }
            catch (ServiceException ex)
            {
                ColorConsole.WriteLine(ConsoleColor.Red, ex.Message);
                Environment.ExitCode = 1;
            }
            catch (Exception ex)
            {
                ColorConsole.WriteLine(ConsoleColor.Red, $"Ошибка работы с базой данных: {ex.Message}");
                Environment.ExitCode = 1;
            }
        }

        private static async Task RunMenuAsync(WorkspaceAccessContext workspace)
        {
            UserSession session = workspace.Session;
            UserService service = workspace.Users;
            ICurrentUserService currentUser = workspace.CurrentUser;
            AppDbContext context = workspace.DbContext;

            while (true)
            {
                Console.WriteLine();

                if (!currentUser.IsAuthenticated)
                {
                    ColorConsole.Write(ConsoleColor.Cyan, "=== TOP Workspace: вход ===");
                    Console.WriteLine("1. Войти");
                    Console.WriteLine("2. Зарегистрироваться (роль «Пользователь»)");
                    Console.WriteLine("0. Выход");

                    string guestChoice = ReadString("Выберите пункт: ").Trim();

                    try
                    {
                        switch (guestChoice)
                        {
                            case "1":
                                await LoginAsync(session, currentUser);
                                break;
                            case "2":
                                await RegisterAsync(context, service, null);
                                break;
                            case "0":
                                ColorConsole.WriteLine(ConsoleColor.Green, "До свидания!");
                                return;
                            default:
                                ColorConsole.WriteLine(ConsoleColor.Yellow, "Неверный пункт меню.");
                                break;
                        }
                    }
                    catch (ServiceException ex)
                    {
                        ColorConsole.WriteLine(ConsoleColor.Red, ex.Message);
                    }
                    catch (Exception ex)
                    {
                        ColorConsole.WriteLine(ConsoleColor.Red, $"Не удалось выполнить операцию: {ex.Message}");
                    }

                    continue;
                }

                ColorConsole.Write(ConsoleColor.Cyan, "=== TOP Workspace ===");
                ShowSessionInfo(currentUser);

                // Базовые действия доступны всем активным ролям (Пользователь, Руководитель, Администратор)
                Console.WriteLine("1. Мой профиль");
                Console.WriteLine("2. Изменить профиль");
                Console.WriteLine("3. Сменить пароль");
                Console.WriteLine("4. Указать фото (путь / URL)");
                Console.WriteLine("5. Показать команды");
                Console.WriteLine("6. Показать пользователей");

                // Действия Руководителя и Администратора
                if (currentUser.IsManager || currentUser.IsAdmin)
                {
                    ColorConsole.Write(ConsoleColor.DarkCyan, "--- Управление командами (Руководитель / Администратор) ---");
                    Console.WriteLine("7. Добавить участника в команду");
                }

                // Действия только Администратора
                if (currentUser.IsAdmin)
                {
                    ColorConsole.Write(ConsoleColor.DarkCyan, "--- Администрирование (Администратор) ---");
                    Console.WriteLine("8. Зарегистрировать пользователя с выбором ролей");
                    Console.WriteLine("9. Назначить роль пользователю");
                    Console.WriteLine("10. Снять роль у пользователя");
                    Console.WriteLine("11. Заблокировать пользователя");
                    Console.WriteLine("12. Разблокировать пользователя");
                }

                Console.WriteLine("0. Выйти из системы");

                string choice = ReadString("Выберите пункт: ").Trim();

                try
                {
                    switch (choice)
                    {
                        case "1":
                            await ShowProfileAsync(service, currentUser);
                            break;
                        case "2":
                            await UpdateProfileAsync(service, session, currentUser);
                            break;
                        case "3":
                            await ChangePasswordAsync(service, currentUser);
                            break;
                        case "4":
                            await SetPhotoAsync(service, session, currentUser);
                            break;
                        case "5":
                            await ShowTeamsAsync(context);
                            break;
                        case "6":
                            await ShowUsersAsync(context);
                            break;
                        case "7":
                            currentUser.EnsureAnyRole("admin", "manager");
                            await AddToTeamAsync(context, service, currentUser);
                            break;
                        case "8":
                            currentUser.EnsureRole("admin");
                            await RegisterAsync(context, service, currentUser);
                            break;
                        case "9":
                            currentUser.EnsureRole("admin");
                            await AssignRoleAsync(context, service, currentUser);
                            break;
                        case "10":
                            currentUser.EnsureRole("admin");
                            await RevokeRoleAsync(context, service, session, currentUser);
                            break;
                        case "11":
                            currentUser.EnsureRole("admin");
                            await BlockAsync(context, service, currentUser);
                            break;
                        case "12":
                            currentUser.EnsureRole("admin");
                            await UnblockAsync(context, service, currentUser);
                            break;
                        case "0":
                            session.Logout();
                            ColorConsole.WriteLine(ConsoleColor.Green, "Вы вышли из системы.");
                            break;
                        default:
                            ColorConsole.WriteLine(ConsoleColor.Yellow, "Неверный пункт меню или недостаточно прав.");
                            break;
                    }
                }
                catch (ServiceException ex)
                {
                    ColorConsole.WriteLine(ConsoleColor.Red, ex.Message);
                }
                catch (Exception ex)
                {
                    ColorConsole.WriteLine(ConsoleColor.Red, $"Не удалось выполнить операцию: {ex.Message}");
                }
            }
        }

        private static async Task RunDemoAsync(WorkspaceAccessContext workspace)
        {
            AppDbContext context = workspace.DbContext;
            UserService service = workspace.Users;
            UserSession session = workspace.Session;
            ICurrentUserService currentUser = workspace.CurrentUser;

            await ShowUsersAsync(context);

            // 1. Вход под руководителем (lead_alpha) и проверка передачи данных через ICurrentUserService
            await session.LoginAsync("lead_alpha", "Pass123");
            ColorConsole.WriteLine(ConsoleColor.Green, $"\n[1] Вход руководителя: {currentUser.FullName}");
            Console.WriteLine($"    Для других команд -> UserId={currentUser.UserId}, Roles=[{string.Join(", ", currentUser.RoleCodes)}], Teams=[{string.Join(", ", currentUser.TeamIds)}]");

            // 2. Проверка разграничения прав: руководитель не может блокировать пользователей
            User devOne = await context.Users.AsNoTracking().SingleAsync(u => u.Login == "dev_one");
            try
            {
                await service.BlockAsync(currentUser.GetRequiredUserId(), devOne.Id);
            }
            catch (ServiceException ex)
            {
                ColorConsole.WriteLine(ConsoleColor.Yellow, $"[2] Ожидаемый запрет для руководителя: {ex.Message}");
            }

            session.Logout();

            // 3. Вход под администратором: блокировка и разблокировка пользователя
            await session.LoginAsync("admin", "Pass123");
            ColorConsole.WriteLine(ConsoleColor.Green, $"\n[3] Вход администратора: {currentUser.FullName} (IsAdmin={currentUser.IsAdmin})");

            await service.BlockAsync(currentUser.GetRequiredUserId(), devOne.Id);
            ColorConsole.WriteLine(ConsoleColor.Green, $"    Пользователь {devOne.Login} заблокирован администратором.");

            session.Logout();

            // 4. Заблокированный пользователь не может войти
            try
            {
                await session.LoginAsync("dev_one", "Pass123");
            }
            catch (ServiceException ex)
            {
                ColorConsole.WriteLine(ConsoleColor.Yellow, $"[4] Ожидаемый отказ во входе заблокированному: {ex.Message}");
            }
            // 5. Разблокировка администратором и смена пароля пользователем
            await session.LoginAsync("admin", "Pass123");
            await service.UnblockAsync(currentUser.GetRequiredUserId(), devOne.Id);
            ColorConsole.WriteLine(ConsoleColor.Green, $"[5] Пользователь {devOne.Login} разблокирован.");
            session.Logout();
            await session.LoginAsync("dev_one", "Pass123");
            await service.ChangePasswordAsync(currentUser.GetRequiredUserId(), "Pass123", "NewPass456");
            ColorConsole.WriteLine(ConsoleColor.Green, "[6] Пароль dev_one успешно изменён на NewPass456.");
            await service.ChangePasswordAsync(currentUser.GetRequiredUserId(), "NewPass456", "Pass123");
            ColorConsole.WriteLine(ConsoleColor.Green, "    Пароль dev_one возвращён на Pass123 для дальнейших тестов.");
            session.Logout();
        }
        private static void ShowSessionInfo(ICurrentUserService currentUser)
        {
            if (!currentUser.IsAuthenticated)
            {
                return;
            }
            string roles = string.Join(", ", currentUser.RoleNames);
            Console.WriteLine($"Вы вошли как: {currentUser.FullName} (ID {currentUser.UserId}, роли: {roles})");
        }
        private static async Task LoginAsync(UserSession session, ICurrentUserService currentUser)
        {
            string login = ReadString("Логин: ");
            string password = ReadString("Пароль: ");
            await session.LoginAsync(login, password);
            ColorConsole.WriteLine(ConsoleColor.Green, $"Вход выполнен: {currentUser.FullName} (ID {currentUser.UserId})");
        }
        private static async Task RegisterAsync(AppDbContext context, UserService service, ICurrentUserService? currentUser)
        {
            ColorConsole.WriteLine(ConsoleColor.Cyan, "Регистрация пользователя");
            if (currentUser == null)
            {
                Console.WriteLine("Новому пользователю будет назначена роль «Пользователь» (user).");
            }
            else
            {
                var roles = await context.Roles.AsNoTracking().OrderBy(r => r.Id).ToListAsync();
                Console.WriteLine($"Доступные роли: {string.Join(", ", roles.Select(r => $"{r.Code} ({r.Name})"))}");
            }
            RegisterUserRequest request = new RegisterUserRequest
            {
                Login = ReadString("Логин: "),
                Password = ReadString("Пароль: "),
                FullName = ReadString("ФИО: "),
                DisplayName = ReadString("Отображаемое имя (можно пусто): "),
                Email = ReadString("Email (можно пусто): "),
                Phone = ReadString("Телефон (можно пусто): "),
                Department = ReadString("Подразделение (можно пусто): "),
                Position = ReadString("Должность (можно пусто): "),
                Roles = new[] { "user" }
            };
            if (currentUser != null)
            {
                request.Roles = ReadString("Коды или названия ролей через запятую: ")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            }
            User user = await service.RegisterAsync(currentUser?.UserId, request);
            ColorConsole.WriteLine(ConsoleColor.Green, $"Пользователь «{user.Login}» зарегистрирован (ID {user.Id}).");
        }
        private static async Task ShowProfileAsync(UserService service, ICurrentUserService currentUser)
        {
            int userId = currentUser.GetRequiredUserId();
            User? user = await service.GetUserAsync(userId)
            ?? throw new ServiceException("Пользователь не найден.");
            string roles = string.Join(", ", user.UserRoles.Select(ur => ur.Role?.Name ?? string.Empty));
            string teams = string.Join(", ", user.TeamMembers.Select(tm => tm.Team?.Name ?? string.Empty));
            string status = user.Status == AccountStatuses.Active ? "активна" : "заблокирована";
            Console.WriteLine();
            ColorConsole.Write(ConsoleColor.Cyan, "Мой профиль:");
            Console.WriteLine($"ID: {user.Id}");
            Console.WriteLine($"Логин: {user.Login}");
            Console.WriteLine($"ФИО: {user.FullName}");
            Console.WriteLine($"Отображаемое имя: {user.DisplayName}");
            Console.WriteLine($"Статус: {status}");
            Console.WriteLine($"Email: {user.Email ?? "—"}");
            Console.WriteLine($"Телефон: {user.Phone ?? "—"}");
            Console.WriteLine($"Подразделение: {user.Department ?? "—"}");
            Console.WriteLine($"Должность: {user.Position ?? "—"}");
            Console.WriteLine($"Роли: {roles}");
            Console.WriteLine($"Команды: {(teams.Length == 0 ? "—" : teams)}");
            Console.WriteLine($"Фото: {user.PhotoUrl ?? "нет"}");
        }
        private static async Task UpdateProfileAsync(UserService service, UserSession session, ICurrentUserService currentUser)
        {
            User user = await service.GetUserAsync(currentUser.GetRequiredUserId())
            ?? throw new ServiceException("Пользователь не найден.");
            string fullNameInput = ReadString($"ФИО [{user.FullName}]: ").Trim();
            string fullName = fullNameInput.Length == 0 ? user.FullName : fullNameInput;
            string displayInput = ReadString($"Отображаемое имя [{user.DisplayName}]: ").Trim();
            string displayName = displayInput.Length == 0 ? user.DisplayName : displayInput;
            string? email = ReadNullableField($"Email [{user.Email ?? "нет"}] (Enter — оставить, «-» — убрать): ", user.Email);
            string? phone = ReadNullableField($"Телефон [{user.Phone ?? "нет"}] (Enter — оставить, «-» — убрать): ", user.Phone);
            string? department = ReadNullableField($"Подразделение [{user.Department ?? "нет"}] (Enter — оставить, «-» — убрать): ", user.Department);
            string? position = ReadNullableField($"Должность [{user.Position ?? "нет"}] (Enter — оставить, «-» — убрать): ", user.Position);
            await service.UpdateProfileAsync(user.Id, fullName, displayName, email, phone, department, position);
            await session.RefreshAsync();
            ColorConsole.WriteLine(ConsoleColor.Green, "Профиль обновлён.");
        }
        private static async Task ChangePasswordAsync(UserService service, ICurrentUserService currentUser)
        {
            string currentPassword = ReadString("Текущий пароль: ");
            string newPassword = ReadString("Новый пароль: ");
            string confirmPassword = ReadString("Повторите новый пароль: ");
            if (newPassword != confirmPassword)
            {
                throw new ServiceException("Новый пароль и подтверждение не совпадают.");
            }
            await service.ChangePasswordAsync(currentUser.GetRequiredUserId(), currentPassword, newPassword);
            ColorConsole.WriteLine(ConsoleColor.Green, "Пароль изменён.");
        }
        private static async Task SetPhotoAsync(UserService service, UserSession session, ICurrentUserService currentUser)
        {
            int userId = currentUser.GetRequiredUserId();
            string photoUrl = ReadString("Путь или URL фото («-» — очистить): ").Trim().Trim('"');
            await service.SetPhotoUrlAsync(userId, photoUrl == "-" ? null : photoUrl);
            await session.RefreshAsync();
            ColorConsole.WriteLine(ConsoleColor.Green, "Фото профиля обновлено.");
        }
        private static async Task AssignRoleAsync(AppDbContext context, UserService service, ICurrentUserService currentUser)
        {
            await ShowUsersAsync(context);
            var roles = await context.Roles.AsNoTracking().OrderBy(r => r.Id).ToListAsync();
            Console.WriteLine($"Роли: {string.Join(", ", roles.Select(r => $"{r.Code} ({r.Name})"))}");
            int userId = ReadRequiredInt("ID пользователя: ");
            string roleInput = ReadString("Код или название роли: ").Trim();
            await service.AssignRoleAsync(currentUser.GetRequiredUserId(), userId, roleInput);
            ColorConsole.WriteLine(ConsoleColor.Green, "Роль назначена.");
        }
        private static async Task RevokeRoleAsync(AppDbContext context, UserService service, UserSession session, ICurrentUserService currentUser)
        {
            await ShowUsersAsync(context);
            int userId = ReadRequiredInt("ID пользователя: ");
            string roleInput = ReadString("Код или название снимаемой роли: ").Trim();
            await service.RevokeRoleAsync(currentUser.GetRequiredUserId(), userId, roleInput);
            if (userId == currentUser.UserId)
            {
                await session.RefreshAsync();
            }
            ColorConsole.WriteLine(ConsoleColor.Green, "Роль снята.");
        }
        private static async Task AddToTeamAsync(AppDbContext context, UserService service, ICurrentUserService currentUser)
        {
            await ShowTeamsAsync(context);
            await ShowUsersAsync(context);
            int teamId = ReadRequiredInt("ID команды: ");
            int userId = ReadRequiredInt("ID пользователя: ");
            string teamRole = ReadString("Роль в команде (например, developer, qa_lead; пусто — member): ").Trim();
            await service.AddToTeamAsync(currentUser.GetRequiredUserId(), teamId, userId, teamRole);
            ColorConsole.WriteLine(ConsoleColor.Green, "Пользователь добавлен в команду.");
        }
        private static async Task BlockAsync(AppDbContext context, UserService service, ICurrentUserService currentUser)
        {
            await ShowUsersAsync(context);
            int userId = ReadRequiredInt("ID пользователя для блокировки: ");
            await service.BlockAsync(currentUser.GetRequiredUserId(), userId);
            ColorConsole.WriteLine(ConsoleColor.Green, "Пользователь заблокирован.");
        }
        private static async Task UnblockAsync(AppDbContext context, UserService service, ICurrentUserService currentUser)
        {
            await ShowUsersAsync(context);
            int userId = ReadRequiredInt("ID пользователя для разблокировки: ");
            await service.UnblockAsync(currentUser.GetRequiredUserId(), userId);
            ColorConsole.WriteLine(ConsoleColor.Green, "Пользователь разблокирован.");
        }
        private static async Task ShowUsersAsync(AppDbContext context)
        {
            var users = await context.Users
                        .AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.TeamMembers).ThenInclude(tm => tm.Team)
            .OrderBy(u => u.Id)
            .ToListAsync();
            Console.WriteLine();
            ColorConsole.Write(ConsoleColor.Cyan, "Пользователи (общая БД):");
            foreach (User user in users)
            {
                string roles = string.Join(", ", user.UserRoles.Select(ur => ur.Role?.Name ?? string.Empty));
                string teams = string.Join(", ", user.TeamMembers.Select(tm => tm.Team?.Name ?? string.Empty));
                string status = user.Status == AccountStatuses.Active ? "активна" : "заблокирована";
                Console.WriteLine(
                $"#{user.Id} {user.Login,-11} | {user.FullName,-26} | {status,-13} | " +
                $"{user.Position ?? "—",-22} | {user.Department ?? "—",-12} | " +
                $"роли: {roles} | команды: {teams}");
            }
        }
        private static async Task ShowTeamsAsync(AppDbContext context)
        {
            var teams = await context.Teams
                        .AsNoTracking()
            .Include(t => t.Members).ThenInclude(m => m.User)
            .OrderBy(t => t.Id)
            .ToListAsync();
            Console.WriteLine();
            ColorConsole.Write(ConsoleColor.Cyan, "Команды:");
            foreach (Team team in teams)
            {
                string members = string.Join(", ", team.Members.Select(m =>
                $"{m.User?.FullName ?? "—"} ({m.TeamRole})"));
                Console.WriteLine($"#{team.Id} {team.Name} | {team.Description ?? "—"} | участники: {members}");
            }
        }
        private static string ReadString(string prompt)
        {
            Console.Write(prompt);
            return Console.ReadLine() ?? string.Empty;
        }
        private static string? ReadNullableField(string prompt, string? currentValue)
        {
            string input = ReadString(prompt).Trim();
            if (input.Length == 0)
            {
                return currentValue;
            }
            return input == "-" ? null : input;
        }
        private static int ReadRequiredInt(string prompt)
        {
            while (true)
            {
                string value = ReadString(prompt).Trim();
                if (int.TryParse(value, out int result))
                {
                    return result;
                }
                ColorConsole.WriteLine(ConsoleColor.Yellow, "Введите целое число.");
            }
        }
    }
}