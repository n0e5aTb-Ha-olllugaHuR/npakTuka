using System.Text;
using Microsoft.EntityFrameworkCore;

namespace TopWorkspace.Data
{
    // Точка входа: запуск меню, демонстрации или генерация SQL-скрипта
    internal class Program
    {
        private static async Task Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            // Режим --script: сохранить SQL-скрипт структуры таблиц без запуска меню
            if (args.Contains("--script"))
            {
                await using AppDbContext scriptContext = new AppDbContext();
                string sql = scriptContext.Database.GenerateCreateScript();
                await File.WriteAllTextAsync("create_tables.sql", sql);
                ColorConsole.WriteLine(ConsoleColor.Green, "Скрипт сохранён: create_tables.sql");
                return;
            }

            try
            {
                // Открываем базу и создаём тестовые данные при первом запуске
                await using AppDbContext context = new AppDbContext();
                await DbInitializer.InitializeAsync(context);
                UserService service = new UserService(context);

                // Режим --demo: автоматическая проверка основных операций
                if (args.Contains("--demo"))
                {
                    await RunDemoAsync(context, service);
                    return;
                }

                await RunMenuAsync(context, service);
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

        // Главное меню: сначала вход/регистрация, затем операции по роли пользователя
        private static async Task RunMenuAsync(AppDbContext context, UserService service)
        {
            UserSession session = new UserSession(service);

            while (true)
            {
                Console.WriteLine();

                if (!session.IsAuthenticated)
                {
                    ColorConsole.Write(ConsoleColor.Cyan, "=== TOP Workspace: вход ===");
                    Console.WriteLine("1. Войти");
                    Console.WriteLine("2. Зарегистрироваться (роль «Сотрудник»)");
                    Console.WriteLine("0. Выход");

                    string guestChoice = ReadString("Выберите пункт: ").Trim();

                    try
                    {
                        switch (guestChoice)
                        {
                            case "1":
                                await LoginAsync(session);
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
                ShowSessionInfo(session);
                Console.WriteLine("1. Мой профиль");
                Console.WriteLine("2. Изменить профиль");
                Console.WriteLine("3. Сменить пароль");
                Console.WriteLine("4. Загрузить фото");
                Console.WriteLine("5. Показать команды");
                Console.WriteLine("6. Показать пользователей");
                Console.WriteLine("7. Зарегистрировать пользователя (администратор)");
                Console.WriteLine("8. Назначить роль (администратор)");
                Console.WriteLine("9. Добавить в команду (администратор, руководитель)");
                Console.WriteLine("10. Заблокировать пользователя (администратор)");
                Console.WriteLine("11. Разблокировать пользователя (администратор)");
                Console.WriteLine("0. Выйти из системы");

                string choice = ReadString("Выберите пункт: ").Trim();

                // Ошибки операции показываем пользователю, но не завершаем программу
                try
                {
                    switch (choice)
                    {
                        case "1":
                            await ShowProfileAsync(service, session);
                            break;
                        case "2":
                            await UpdateProfileAsync(context, service, session);
                            break;
                        case "3":
                            await ChangePasswordAsync(service, session);
                            break;
                        case "4":
                            await SetPhotoAsync(service, session);
                            break;
                        case "5":
                            await ShowTeamsAsync(context);
                            break;
                        case "6":
                            await ShowUsersAsync(context);
                            break;
                        case "7":
                            await RegisterAsync(context, service, session);
                            break;
                        case "8":
                            await AssignRoleAsync(context, service, session);
                            break;
                        case "9":
                            await AddToTeamAsync(context, service, session);
                            break;
                        case "10":
                            await BlockAsync(context, service, session);
                            break;
                        case "11":
                            await UnblockAsync(context, service, session);
                            break;
                        case "0":
                            session.Logout();
                            ColorConsole.WriteLine(ConsoleColor.Green, "Вы вышли из системы.");
                            break;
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
            }
        }

        // Автоматическая демонстрация: успешный и неуспешный вход, права, блокировка, профиль и фото
        private static async Task RunDemoAsync(AppDbContext context, UserService service)
        {
            await ShowUsersAsync(context);

            UserSession session = new UserSession(service);

            // Неуспешный вход с неверным паролем
            try
            {
                await session.LoginAsync("ivanov", "wrong");
            }
            catch (ServiceException ex)
            {
                ColorConsole.WriteLine(ConsoleColor.Yellow, $"Ожидаемая ошибка входа: {ex.Message}");
            }

            // Успешный вход обычного руководителя
            User logged = await session.LoginAsync("ivanov", "Pass123");
            ColorConsole.WriteLine(ConsoleColor.Green, $"\nВход выполнен: {logged.FullName}");
            Console.WriteLine($"Текущий пользователь для других модулей: {session.CurrentUser?.FullName}, ID = {session.UserId}");

            // Ограничение доступа: руководитель не может блокировать пользователей
            User petrova = await context.Users.AsNoTracking().SingleAsync(u => u.Login == "petrova");
            try
            {
                await service.BlockAsync(session.UserId!.Value, petrova.UserId);
            }
            catch (ServiceException ex)
            {
                ColorConsole.WriteLine(ConsoleColor.Yellow, $"Ожидаемая ошибка доступа: {ex.Message}");
            }

            session.Logout();

            // Администратор блокирует ivanov — после этого вход запрещён
            await session.LoginAsync("admin", "Pass123");
            await service.BlockAsync(session.UserId!.Value, logged.UserId);
            session.Logout();

            try
            {
                await session.LoginAsync("ivanov", "Pass123");
            }
            catch (ServiceException ex)
            {
                ColorConsole.WriteLine(ConsoleColor.Yellow, $"Ожидаемая ошибка входа: {ex.Message}");
            }

            // Администратор разблокирует ivanov
            User admin = await session.LoginAsync("admin", "Pass123");
            await service.UnblockAsync(session.UserId!.Value, logged.UserId);
            ColorConsole.WriteLine(ConsoleColor.Green, "Пользователь ivanov разблокирован.");

            // Последнего активного администратора заблокировать нельзя
            try
            {
                await service.BlockAsync(session.UserId!.Value, admin.UserId);
            }
            catch (ServiceException ex)
            {
                ColorConsole.WriteLine(ConsoleColor.Yellow, $"Ожидаемая ошибка: {ex.Message}");
            }

            // Проверяем обновление профиля и сохранение фото в базу
            await service.UpdateProfileAsync(
                petrova.UserId,
                petrova.FullName,
                petrova.Email,
                "+7 900 000-00-03",
                petrova.DepartmentId,
                petrova.PositionId);
            byte[] photo = { 0x89, 0x50, 0x4E, 0x47 };
            await service.SetPhotoAsync(petrova.UserId, photo, "image/png");
            UserPhoto? savedPhoto = await service.GetPhotoAsync(petrova.UserId);
            ColorConsole.WriteLine(ConsoleColor.Green, $"Фото petrova сохранено: {savedPhoto?.Data.Length ?? 0} байт ({savedPhoto?.ContentType}).");

            await ShowTeamsAsync(context);
        }

        // Показывает, кто сейчас вошёл и какие у него роли
        private static void ShowSessionInfo(UserSession session)
        {
            User? user = session.CurrentUser;
            if (user == null)
            {
                return;
            }

            string roles = string.Join(", ", user.UserRoles.Select(ur => ur.Role?.Name ?? string.Empty));
            Console.WriteLine($"Вы вошли как: {user.FullName} (ID {user.UserId}, роли: {roles})");
        }

        private static async Task LoginAsync(UserSession session)
        {
            string login = ReadString("Логин: ");
            string password = ReadString("Пароль: ");
            User user = await session.LoginAsync(login, password);
            ColorConsole.WriteLine(ConsoleColor.Green, $"Вход выполнен: {user.FullName} (ID {user.UserId})");
        }

        // Регистрация: без входа создаётся только «Сотрудник», администратор может выбрать роли
        private static async Task RegisterAsync(AppDbContext context, UserService service, UserSession? session)
        {
            ColorConsole.WriteLine(ConsoleColor.Cyan, "Регистрация пользователя");

            List<Department> departments = await context.Departments.AsNoTracking().OrderBy(d => d.DepartmentId).ToListAsync();
            List<Position> positions = await context.Positions.AsNoTracking().OrderBy(p => p.PositionId).ToListAsync();

            if (session == null)
            {
                Console.WriteLine("Новому пользователю будет назначена роль «Сотрудник».");
            }
            else
            {
                List<string> roles = await context.Roles.AsNoTracking().OrderBy(r => r.RoleId).Select(r => r.Name).ToListAsync();
                Console.WriteLine($"Роли: {string.Join(", ", roles)}");
            }

            Console.WriteLine($"Подразделения: {string.Join(", ", departments.Select(d => $"{d.DepartmentId} — {d.Name}"))}");
            Console.WriteLine($"Должности: {string.Join(", ", positions.Select(p => $"{p.PositionId} — {p.Name}"))}");

            RegisterUserRequest request = new RegisterUserRequest
            {
                Login = ReadString("Логин: "),
                Password = ReadString("Пароль: "),
                FullName = ReadString("ФИО: "),
                Email = ReadString("Email: "),
                Phone = ReadString("Телефон (можно пусто): "),
                DepartmentId = ReadOptionalInt("ID подразделения (можно пусто): "),
                PositionId = ReadOptionalInt("ID должности (можно пусто): "),
                Roles = new[] { "Сотрудник" }
            };

            if (session != null)
            {
                request.Roles = ReadString("Роли через запятую: ")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            }

            int? actorId = session?.UserId;
            User user = await service.RegisterAsync(actorId, request);
            ColorConsole.WriteLine(ConsoleColor.Green, $"Пользователь «{user.Login}» зарегистрирован (ID {user.UserId}).");
        }

        // Профиль текущего пользователя: данные, роли, команды и наличие фото
        private static async Task ShowProfileAsync(UserService service, UserSession session)
        {
            int userId = session.UserId!.Value;
            User? user = await service.GetUserAsync(userId)
                ?? throw new ServiceException("Пользователь не найден.");
            UserPhoto? photo = await service.GetPhotoAsync(userId);

            string roles = string.Join(", ", user.UserRoles.Select(ur => ur.Role?.Name ?? string.Empty));
            string teams = string.Join(", ", user.TeamMembers.Select(tm => tm.Team?.Name ?? string.Empty));
            string status = user.Status == AccountStatus.Active ? "активна" : "заблокирована";
            string photoInfo = photo == null ? "нет" : $"{photo.ContentType}, {photo.Data.Length} байт";

            Console.WriteLine();
            ColorConsole.Write(ConsoleColor.Cyan, "Мой профиль:");
            Console.WriteLine($"ID: {user.UserId}");
            Console.WriteLine($"Логин: {user.Login}");
            Console.WriteLine($"ФИО: {user.FullName}");
            Console.WriteLine($"Статус: {status}");
            Console.WriteLine($"Email: {user.Email}");
            Console.WriteLine($"Телефон: {user.Phone ?? "—"}");
            Console.WriteLine($"Подразделение: {user.Department?.Name ?? "—"}");
            Console.WriteLine($"Должность: {user.Position?.Name ?? "—"}");
            Console.WriteLine($"Роли: {roles}");
            Console.WriteLine($"Команды: {(teams.Length == 0 ? "—" : teams)}");
            Console.WriteLine($"Фото: {photoInfo}");
        }

        // Редактирование своего профиля: пустой ввод оставляет текущее значение, «-» очищает поле
        private static async Task UpdateProfileAsync(AppDbContext context, UserService service, UserSession session)
        {
            User user = await service.GetUserAsync(session.UserId!.Value)
                ?? throw new ServiceException("Пользователь не найден.");

            List<Department> departments = await context.Departments.AsNoTracking().OrderBy(d => d.DepartmentId).ToListAsync();
            List<Position> positions = await context.Positions.AsNoTracking().OrderBy(p => p.PositionId).ToListAsync();
            Console.WriteLine($"Подразделения: {string.Join(", ", departments.Select(d => $"{d.DepartmentId} — {d.Name}"))}");
            Console.WriteLine($"Должности: {string.Join(", ", positions.Select(p => $"{p.PositionId} — {p.Name}"))}");

            string fullNameInput = ReadString($"ФИО [{user.FullName}]: ").Trim();
            string fullName = fullNameInput.Length == 0 ? user.FullName : fullNameInput;

            string emailInput = ReadString($"Email [{user.Email}]: ").Trim();
            string email = emailInput.Length == 0 ? user.Email : emailInput;

            string phoneInput = ReadString($"Телефон [{user.Phone ?? "нет"}] (Enter — оставить, «-» — убрать): ").Trim();
            string? phone;
            if (phoneInput.Length == 0)
            {
                phone = user.Phone;
            }
            else if (phoneInput == "-")
            {
                phone = null;
            }
            else
            {
                phone = phoneInput;
            }

            int? departmentId = ReadProfileInt(
                $"ID подразделения [{user.DepartmentId?.ToString() ?? "нет"}] (Enter — оставить, «-» — убрать): ",
                user.DepartmentId);
            int? positionId = ReadProfileInt(
                $"ID должности [{user.PositionId?.ToString() ?? "нет"}] (Enter — оставить, «-» — убрать): ",
                user.PositionId);

            await service.UpdateProfileAsync(user.UserId, fullName, email, phone, departmentId, positionId);
            await session.RefreshAsync();
            ColorConsole.WriteLine(ConsoleColor.Green, "Профиль обновлён.");
        }

        // Смена собственного пароля с проверкой текущего пароля
        private static async Task ChangePasswordAsync(UserService service, UserSession session)
        {
            string currentPassword = ReadString("Текущий пароль: ");
            string newPassword = ReadString("Новый пароль: ");
            string confirmPassword = ReadString("Повторите новый пароль: ");

            if (newPassword != confirmPassword)
            {
                throw new ServiceException("Новый пароль и подтверждение не совпадают.");
            }

            await service.ChangePasswordAsync(session.UserId!.Value, currentPassword, newPassword);
            ColorConsole.WriteLine(ConsoleColor.Green, "Пароль изменён.");
        }

        // Загрузка фото: формат определяем по расширению файла
        private static async Task SetPhotoAsync(UserService service, UserSession session)
        {
            int userId = session.UserId!.Value;
            string path = ReadString("Путь к файлу (JPEG или PNG): ").Trim().Trim('"');

            if (!File.Exists(path))
            {
                ColorConsole.WriteLine(ConsoleColor.Yellow, "Файл не найден.");
                return;
            }

            string extension = Path.GetExtension(path).ToLowerInvariant();
            string contentType;
            if (extension == ".jpg" || extension == ".jpeg")
            {
                contentType = "image/jpeg";
            }
            else if (extension == ".png")
            {
                contentType = "image/png";
            }
            else
            {
                ColorConsole.WriteLine(ConsoleColor.Yellow, "Допустимые форматы фото: JPEG и PNG.");
                return;
            }

            byte[] data = await File.ReadAllBytesAsync(path);
            await service.SetPhotoAsync(userId, data, contentType);
            ColorConsole.WriteLine(ConsoleColor.Green, $"Фото загружено: {data.Length} байт.");
        }

        private static async Task AssignRoleAsync(AppDbContext context, UserService service, UserSession session)
        {
            await ShowUsersAsync(context);

            List<string> roles = await context.Roles.AsNoTracking().OrderBy(r => r.RoleId).Select(r => r.Name).ToListAsync();
            Console.WriteLine($"Роли: {string.Join(", ", roles)}");

            int userId = ReadRequiredInt("ID пользователя: ");
            string roleName = ReadString("Название роли: ").Trim();

            await service.AssignRoleAsync(session.UserId!.Value, userId, roleName);
            ColorConsole.WriteLine(ConsoleColor.Green, "Роль назначена.");
        }

        private static async Task AddToTeamAsync(AppDbContext context, UserService service, UserSession session)
        {
            await ShowTeamsAsync(context);
            await ShowUsersAsync(context);

            int teamId = ReadRequiredInt("ID команды: ");
            int userId = ReadRequiredInt("ID пользователя: ");
            string teamRole = ReadString("Роль в команде (можно пусто): ").Trim();

            await service.AddToTeamAsync(session.UserId!.Value, teamId, userId, teamRole.Length == 0 ? null : teamRole);
            ColorConsole.WriteLine(ConsoleColor.Green, "Пользователь добавлен в команду.");
        }

        private static async Task BlockAsync(AppDbContext context, UserService service, UserSession session)
        {
            await ShowUsersAsync(context);
            int userId = ReadRequiredInt("ID пользователя для блокировки: ");
            await service.BlockAsync(session.UserId!.Value, userId);
            ColorConsole.WriteLine(ConsoleColor.Green, "Пользователь заблокирован.");
        }

        private static async Task UnblockAsync(AppDbContext context, UserService service, UserSession session)
        {
            await ShowUsersAsync(context);
            int userId = ReadRequiredInt("ID пользователя для разблокировки: ");
            await service.UnblockAsync(session.UserId!.Value, userId);
            ColorConsole.WriteLine(ConsoleColor.Green, "Пользователь разблокирован.");
        }

        // Вывод пользователей с ролями, профилем и командами
        private static async Task ShowUsersAsync(AppDbContext context)
        {
            List<User> users = await context.Users
                .AsNoTracking()
                .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                .Include(u => u.Department)
                .Include(u => u.Position)
                .Include(u => u.TeamMembers).ThenInclude(tm => tm.Team)
                .OrderBy(u => u.UserId)
                .ToListAsync();

            Console.WriteLine();
            ColorConsole.Write(ConsoleColor.Cyan, "Пользователи:");
            foreach (User user in users)
            {
                string roles = string.Join(", ", user.UserRoles.Select(ur => ur.Role?.Name ?? string.Empty));
                string teams = string.Join(", ", user.TeamMembers.Select(tm => tm.Team?.Name ?? string.Empty));
                string status = user.Status == AccountStatus.Active ? "активна" : "заблокирована";
                Console.WriteLine(
                    $"#{user.UserId} {user.Login,-8} | {user.FullName,-24} | {status,-13} | " +
                    $"{user.Position?.Name ?? "—",-22} | {user.Department?.Name ?? "—",-14} | " +
                    $"роли: {roles} | команды: {teams}");
            }
        }

        // Вывод команд вместе с их участниками
        private static async Task ShowTeamsAsync(AppDbContext context)
        {
            List<Team> teams = await context.Teams
                .AsNoTracking()
                .Include(t => t.Members).ThenInclude(m => m.User)
                .OrderBy(t => t.TeamId)
                .ToListAsync();

            Console.WriteLine();
            ColorConsole.Write(ConsoleColor.Cyan, "Команды:");
            foreach (Team team in teams)
            {
                string members = string.Join(", ", team.Members.Select(m =>
                    $"{m.User?.FullName ?? "—"} ({m.TeamRole ?? "участник"})"));
                Console.WriteLine($"#{team.TeamId} {team.Name} | {team.Description ?? "—"} | участники: {members}");
            }
        }

        // Чтение строки из консоли; при завершении ввода возвращаем пустую строку
        private static string ReadString(string prompt)
        {
            Console.Write(prompt);
            return Console.ReadLine() ?? string.Empty;
        }

        // Чтение обязательного целого числа с повторным запросом при ошибке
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

        // Чтение необязательного целого числа: пустая строка означает «не указано»
        private static int? ReadOptionalInt(string prompt)
        {
            while (true)
            {
                string value = ReadString(prompt).Trim();
                if (value.Length == 0)
                {
                    return null;
                }
                if (int.TryParse(value, out int result))
                {
                    return result;
                }
                ColorConsole.WriteLine(ConsoleColor.Yellow, "Введите целое число или оставьте строку пустой.");
            }
        }

        // Чтение ID для профиля: Enter оставляет старое значение, «-» очищает поле
        private static int? ReadProfileInt(string prompt, int? currentValue)
        {
            while (true)
            {
                string value = ReadString(prompt).Trim();
                if (value.Length == 0)
                {
                    return currentValue;
                }
                if (value == "-")
                {
                    return null;
                }
                if (int.TryParse(value, out int result))
                {
                    return result;
                }
                ColorConsole.WriteLine(ConsoleColor.Yellow, "Введите ID, «-» для очистки или оставьте строку пустой.");
            }
        }
    }
}
