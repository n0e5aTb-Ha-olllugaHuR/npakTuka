using Microsoft.EntityFrameworkCore;

namespace TopWorkspace.Data
{
    // Первичное создание базы и заполнение её тестовыми данными
    public static class DbInitializer
    {
        public static async Task InitializeAsync(AppDbContext context)
        {
            // Создаём файл базы и таблицы, если их ещё нет
            await context.Database.EnsureCreatedAsync();

            // Справочники заполняем только при первом запуске
            if (!await context.Roles.AnyAsync())
            {
                context.Roles.AddRange(
                    new Role[]
                    {
                        new Role { Name = "Администратор", Description = "Полный доступ к системе" },
                        new Role { Name = "Руководитель", Description = "Управление командой и проектами" },
                        new Role { Name = "Сотрудник", Description = "Работа с назначенными задачами" }
                    });
            }

            if (!await context.Departments.AnyAsync())
            {
                context.Departments.AddRange(
                    new Department[]
                    {
                        new Department { Name = "ИТ-отдел", Description = "Разработка и поддержка ПО" },
                        new Department { Name = "Отдел качества", Description = "Тестирование" }
                    });
            }

            if (!await context.Positions.AnyAsync())
            {
                context.Positions.AddRange(
                    new Position[]
                    {
                        new Position { Name = "Администратор системы" },
                        new Position { Name = "Руководитель проекта" },
                        new Position { Name = "Разработчик" },
                        new Position { Name = "Тестировщик" }
                    });
            }

            if (!await context.Teams.AnyAsync())
            {
                context.Teams.AddRange(
                    new Team[]
                    {
                        new Team { Name = "Команда 1", Description = "Разработка модуля пользователей" },
                        new Team { Name = "Команда 2", Description = "Разработка модуля задач" }
                    });
            }

            // Сохраняем справочники, чтобы EF присвоил им ID
            await context.SaveChangesAsync();

            // Тестовых пользователей создаём один раз
            if (await context.Users.AnyAsync())
            {
                return;
            }

            // Помощники для получения ID подразделения и должности по названию
            int Dep(string name)
            {
                return context.Departments.Single(d => d.Name == name).DepartmentId;
            }

            int Pos(string name)
            {
                return context.Positions.Single(p => p.Name == name).PositionId;
            }

            // Пользователи создаются через сервис, чтобы пароли сразу хешировались
            UserService users = new UserService(context);

            User admin = await users.RegisterBySystemAsync(new RegisterUserRequest
            {
                Login = "admin",
                Password = "Pass123",
                FullName = "Администратор Системы",
                Email = "admin@top.local",
                Roles = new[] { "Администратор" },
                Phone = "+7 900 000-00-01",
                DepartmentId = Dep("ИТ-отдел"),
                PositionId = Pos("Администратор системы")
            });

            User ivanov = await users.RegisterBySystemAsync(new RegisterUserRequest
            {
                Login = "ivanov",
                Password = "Pass123",
                FullName = "Иванов Иван Иванович",
                Email = "ivanov@top.local",
                Roles = new[] { "Руководитель", "Сотрудник" },
                Phone = "+7 900 000-00-02",
                DepartmentId = Dep("ИТ-отдел"),
                PositionId = Pos("Руководитель проекта")
            });

            User petrova = await users.RegisterBySystemAsync(new RegisterUserRequest
            {
                Login = "petrova",
                Password = "Pass123",
                FullName = "Петрова Анна Сергеевна",
                Email = "petrova@top.local",
                Roles = new[] { "Сотрудник" },
                DepartmentId = Dep("ИТ-отдел"),
                PositionId = Pos("Разработчик")
            });

            User sidorov = await users.RegisterBySystemAsync(new RegisterUserRequest
            {
                Login = "sidorov",
                Password = "Pass123",
                FullName = "Сидоров Пётр Алексеевич",
                Email = "sidorov@top.local",
                Roles = new[] { "Сотрудник" },
                DepartmentId = Dep("Отдел качества"),
                PositionId = Pos("Тестировщик")
            });

            // Распределяем пользователей по командам
            Team team1 = await context.Teams.FirstAsync(t => t.Name == "Команда 1");
            Team team2 = await context.Teams.FirstAsync(t => t.Name == "Команда 2");

            await users.AddToTeamAsync(admin.UserId, team1.TeamId, ivanov.UserId, "Руководитель");
            await users.AddToTeamAsync(admin.UserId, team1.TeamId, petrova.UserId, "Участник");
            await users.AddToTeamAsync(admin.UserId, team2.TeamId, sidorov.UserId, "Участник");
        }
    }
}
