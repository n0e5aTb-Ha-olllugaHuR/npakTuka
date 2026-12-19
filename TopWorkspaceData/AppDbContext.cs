using Microsoft.EntityFrameworkCore;

namespace TopWorkspace.Data
{
    // Контекст EF Core для работы с общей базой данных TOP Workspace (SQLite)
    public class AppDbContext : DbContext
    {
        public static string DefaultDbPath => Path.Combine(AppContext.BaseDirectory, "Database", "top_workspace.db");
        public static string DefaultConnectionString => $"Data Source={DefaultDbPath}";

        private readonly string connectionString;

        public AppDbContext()
            : this(DefaultConnectionString)
        {
        }

        public AppDbContext(string connectionString)
        {
            this.connectionString = connectionString;
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<UserRole> UserRoles => Set<UserRole>();
        public DbSet<Team> Teams => Set<Team>();
        public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
        public DbSet<Project> Projects => Set<Project>();
        public DbSet<ProjectTeam> ProjectTeams => Set<ProjectTeam>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite(connectionString);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Role>(e =>
            {
                e.ToTable("roles");
                e.HasKey(x => x.Id);
                e.Property(x => x.Id).HasColumnName("id");
                e.Property(x => x.Code).HasColumnName("code").IsRequired();
                e.Property(x => x.Name).HasColumnName("name").IsRequired();
                e.Property(x => x.Description).HasColumnName("description");
                e.HasIndex(x => x.Code).IsUnique();
            });

            modelBuilder.Entity<User>(e =>
            {
                e.ToTable("users");
                e.HasKey(x => x.Id);
                e.Property(x => x.Id).HasColumnName("id");
                e.Property(x => x.Login).HasColumnName("login").IsRequired();
                e.Property(x => x.PasswordHash).HasColumnName("password_hash").IsRequired();
                e.Property(x => x.FullName).HasColumnName("full_name").IsRequired();
                e.Property(x => x.DisplayName).HasColumnName("display_name").IsRequired();
                e.Property(x => x.Email).HasColumnName("email");
                e.Property(x => x.Phone).HasColumnName("phone");
                e.Property(x => x.Position).HasColumnName("position");
                e.Property(x => x.Department).HasColumnName("department");
                e.Property(x => x.PhotoUrl).HasColumnName("photo_url");
                e.Property(x => x.Status).HasColumnName("status").HasDefaultValue(AccountStatuses.Active);
                e.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("datetime('now')");
                e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("datetime('now')");

                e.HasIndex(x => x.Login).IsUnique();
                e.HasIndex(x => x.Email).IsUnique();
            });

            modelBuilder.Entity<UserRole>(e =>
            {
                e.ToTable("user_roles");
                e.HasKey(x => new { x.UserId, x.RoleId });
                e.Property(x => x.UserId).HasColumnName("user_id");
                e.Property(x => x.RoleId).HasColumnName("role_id");
                e.Property(x => x.AssignedAt).HasColumnName("assigned_at").HasDefaultValueSql("datetime('now')");

                e.HasOne(x => x.User).WithMany(u => u.UserRoles)
                    .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Role).WithMany(r => r.UserRoles)
                    .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Team>(e =>
            {
                e.ToTable("teams");
                e.HasKey(x => x.Id);
                e.Property(x => x.Id).HasColumnName("id");
                e.Property(x => x.Name).HasColumnName("name").IsRequired();
                e.Property(x => x.Description).HasColumnName("description");
                e.Property(x => x.LeaderId).HasColumnName("leader_id");
                e.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("datetime('now')");

                e.HasIndex(x => x.Name).IsUnique();
                e.HasOne(x => x.Leader).WithMany(u => u.LedTeams)
                    .HasForeignKey(x => x.LeaderId).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<TeamMember>(e =>
            {
                e.ToTable("team_members");
                e.HasKey(x => new { x.TeamId, x.UserId });
                e.Property(x => x.TeamId).HasColumnName("team_id");
                e.Property(x => x.UserId).HasColumnName("user_id");
                e.Property(x => x.TeamRole).HasColumnName("team_role").HasDefaultValue("member");
                e.Property(x => x.JoinedAt).HasColumnName("joined_at").HasDefaultValueSql("datetime('now')");

                e.HasOne(x => x.Team).WithMany(t => t.Members)
                    .HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.User).WithMany(u => u.TeamMembers)
                    .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Project>(e =>
            {
                e.ToTable("projects");
                e.HasKey(x => x.Id);
                e.Property(x => x.Id).HasColumnName("id");
                e.Property(x => x.Name).HasColumnName("name").IsRequired();
                e.Property(x => x.Description).HasColumnName("description");
                e.Property(x => x.OwnerTeamId).HasColumnName("owner_team_id");
                e.Property(x => x.CreatedBy).HasColumnName("created_by");
                e.Property(x => x.Status).HasColumnName("status").HasDefaultValue("active");
                e.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("datetime('now')");

                e.HasOne(x => x.OwnerTeam).WithMany()
                    .HasForeignKey(x => x.OwnerTeamId).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<ProjectTeam>(e =>
            {
                e.ToTable("project_teams");
                e.HasKey(x => new { x.ProjectId, x.TeamId });
                e.Property(x => x.ProjectId).HasColumnName("project_id");
                e.Property(x => x.TeamId).HasColumnName("team_id");
                e.Property(x => x.AccessRole).HasColumnName("access_role").HasDefaultValue("contributor");
                e.Property(x => x.AssignedAt).HasColumnName("assigned_at").HasDefaultValueSql("datetime('now')");

                e.HasOne(x => x.Project).WithMany(p => p.ProjectTeams)
                    .HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Team).WithMany(t => t.ProjectTeams)
                    .HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
