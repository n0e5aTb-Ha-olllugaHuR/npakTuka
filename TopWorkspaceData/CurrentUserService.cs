namespace TopWorkspace.Data
{
    // Единый контракт текущего пользователя и проверки прав для всех команд (чаты, задачи, Kanban, Scrum)
    public interface ICurrentUserService
    {
        bool IsAuthenticated { get; }
        int? UserId { get; }
        User? CurrentUser { get; }
        string FullName { get; }
        string DisplayName { get; }
        string Login { get; }

        IReadOnlyList<string> RoleCodes { get; }
        IReadOnlyList<string> RoleNames { get; }
        IReadOnlyList<int> TeamIds { get; }

        bool IsAdmin { get; }
        bool IsManager { get; }
        bool IsUser { get; }

        int GetRequiredUserId();
        bool HasRole(string roleCodeOrName);
        bool HasAnyRole(params string[] roleCodesOrNames);
        bool IsInTeam(int teamId);

        // Готовые проверки доступа для вызова из других модулей (выбрасывают ServiceException при отказе)
        void EnsureAuthenticated();
        void EnsureRole(string roleCodeOrName);
        void EnsureAnyRole(params string[] roleCodesOrNames);
    }

    // Реализация сервиса текущего пользователя поверх UserSession
    public class CurrentUserService : ICurrentUserService
    {
        private readonly UserSession session;

        public CurrentUserService(UserSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        public bool IsAuthenticated => session.IsAuthenticated;
        public int? UserId => session.UserId;
        public User? CurrentUser => session.CurrentUser;
        public string FullName => session.CurrentUser?.FullName ?? string.Empty;
        public string DisplayName => session.CurrentUser?.DisplayName ?? string.Empty;
        public string Login => session.CurrentUser?.Login ?? string.Empty;

        public IReadOnlyList<string> RoleCodes =>
            session.CurrentUser == null
                ? Array.Empty<string>()
                : session.CurrentUser.UserRoles
                    .Select(ur => ur.Role?.Code)
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Cast<string>()
                    .Distinct()
                    .ToList();

        public IReadOnlyList<string> RoleNames =>
            session.CurrentUser == null
                ? Array.Empty<string>()
                : session.CurrentUser.UserRoles
                    .Select(ur => ur.Role?.Name)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Cast<string>()
                    .Distinct()
                    .ToList();

        public IReadOnlyList<int> TeamIds =>
            session.CurrentUser == null
                ? Array.Empty<int>()
                : session.CurrentUser.TeamMembers
                    .Select(tm => tm.TeamId)
                    .Distinct()
                    .ToList();

        public bool IsAdmin => HasRole("admin");
        public bool IsManager => HasRole("manager");
        public bool IsUser => HasAnyRole("user", "Сотрудник");

        public int GetRequiredUserId()
        {
            EnsureAuthenticated();
            return session.UserId!.Value;
        }

        public bool HasRole(string roleCodeOrName) => session.HasRole(roleCodeOrName);

        public bool HasAnyRole(params string[] roleCodesOrNames) =>
            session.CurrentUser != null &&
            roleCodesOrNames != null &&
            roleCodesOrNames.Any(r => session.HasRole(r));

        public bool IsInTeam(int teamId) =>
            session.CurrentUser != null &&
            session.CurrentUser.TeamMembers.Any(tm => tm.TeamId == teamId);

        public void EnsureAuthenticated()
        {
            if (!session.IsAuthenticated || session.CurrentUser == null)
            {
                throw new ServiceException("Требуется авторизация в системе.");
            }
            if (session.CurrentUser.Status == AccountStatuses.Blocked)
            {
                throw new ServiceException("Ваша учётная запись заблокирована.");
            }
        }

        public void EnsureRole(string roleCodeOrName)
        {
            EnsureAuthenticated();
            if (!HasRole(roleCodeOrName))
            {
                throw new ServiceException($"Доступ запрещён. Требуется роль: «{roleCodeOrName}».");
            }
        }

        public void EnsureAnyRole(params string[] roleCodesOrNames)
        {
            EnsureAuthenticated();
            if (!HasAnyRole(roleCodesOrNames))
            {
                string required = string.Join(" или ", roleCodesOrNames.Select(r => $"«{r}»"));
                throw new ServiceException($"Доступ запрещён. Требуется роль: {required}.");
            }
        }
    }
}
