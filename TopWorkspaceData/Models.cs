namespace TopWorkspace.Data
{
    // Константы статусов учётной записи в общей БД ('active' / 'blocked')
    public static class AccountStatuses
    {
        public const string Active = "active";
        public const string Blocked = "blocked";
    }

    // Роль пользователя (таблица roles)
    public class Role
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }

        public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    }

    // Пользователь (таблица users)
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Position { get; set; }
        public string? Department { get; set; }
        public string? PhotoUrl { get; set; }
        public string Status { get; set; } = AccountStatuses.Active;
        public string CreatedAt { get; set; } = string.Empty;
        public string UpdatedAt { get; set; } = string.Empty;

        public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
        public ICollection<TeamMember> TeamMembers { get; set; } = new List<TeamMember>();
        public ICollection<Team> LedTeams { get; set; } = new List<Team>();
    }

    // Связь «пользователь — роль» (таблица user_roles, M:N)
    public class UserRole
    {
        public int UserId { get; set; }
        public User? User { get; set; }

        public int RoleId { get; set; }
        public Role? Role { get; set; }

        public string AssignedAt { get; set; } = string.Empty;
    }

    // Команда (таблица teams)
    public class Team
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int? LeaderId { get; set; }
        public User? Leader { get; set; }
        public string CreatedAt { get; set; } = string.Empty;

        public ICollection<TeamMember> Members { get; set; } = new List<TeamMember>();
        public ICollection<ProjectTeam> ProjectTeams { get; set; } = new List<ProjectTeam>();
    }

    // Членство пользователя в команде (таблица team_members, M:N)
    public class TeamMember
    {
        public int TeamId { get; set; }
        public Team? Team { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        public string TeamRole { get; set; } = "member";
        public string JoinedAt { get; set; } = string.Empty;
    }

    // Проект (таблица projects)
    public class Project
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int? OwnerTeamId { get; set; }
        public Team? OwnerTeam { get; set; }
        public int? CreatedBy { get; set; }
        public string Status { get; set; } = "active";
        public string CreatedAt { get; set; } = string.Empty;

        public ICollection<ProjectTeam> ProjectTeams { get; set; } = new List<ProjectTeam>();
    }

    // Участие команд в проектах (таблица project_teams, M:N)
    public class ProjectTeam
    {
        public int ProjectId { get; set; }
        public Project? Project { get; set; }

        public int TeamId { get; set; }
        public Team? Team { get; set; }

        public string AccessRole { get; set; } = "contributor";
        public string AssignedAt { get; set; } = string.Empty;
    }
}
