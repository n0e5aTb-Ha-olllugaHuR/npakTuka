using Microsoft.EntityFrameworkCore;

namespace TopWorkspace.Data
{
    // Проверка готовности общей базы данных TOP Workspace
    public static class DbInitializer
    {
        public static async Task InitializeAsync(AppDbContext context)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AppDbContext.DefaultDbPath)!);

            // Если файл общей базы ещё не скопирован в выходную папку — создаём структуру из schema_sqlite.sql
            if (!File.Exists(AppDbContext.DefaultDbPath))
            {
                string schemaPath = Path.Combine(AppContext.BaseDirectory, "Database", "schema_sqlite.sql");
                if (File.Exists(schemaPath))
                {
                    await context.Database.OpenConnectionAsync();
                    string schemaSql = await File.ReadAllTextAsync(schemaPath);
                    await context.Database.ExecuteSqlRawAsync(schemaSql);
                }
                else
                {
                    await context.Database.EnsureCreatedAsync();
                }
            }

            // Если справочник ролей пуст — добавляем 3 согласованные роли (admin, manager, user)
            if (!await context.Roles.AnyAsync())
            {
                context.Roles.AddRange(
                    new Role { Code = "admin", Name = "Администратор", Description = "Полный доступ, управление учетными записями и блокировка" },
                    new Role { Code = "manager", Name = "Руководитель", Description = "Управление проектами, командами и спринтами" },
                    new Role { Code = "user", Name = "Пользователь", Description = "Стандартная работа с задачами, досками и чатами" }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}
