namespace TopWorkspace.Data
{
    // Сессия текущего пользователя
    public class UserSession
    {
        private readonly UserService service;

        public UserSession(UserService service)
        {
            this.service = service;
        }

        public User? CurrentUser { get; private set; }
        public int? UserId => CurrentUser?.Id;
        public bool IsAuthenticated => CurrentUser != null;

        public async Task<User> LoginAsync(string login, string password)
        {
            User user = await service.AuthenticateAsync(login, password);
            CurrentUser = user;
            return user;
        }

        public void Logout()
        {
            CurrentUser = null;
        }

        public async Task RefreshAsync()
        {
            if (CurrentUser == null)
            {
                return;
            }

            User? actual = await service.GetUserAsync(CurrentUser.Id);
            if (actual != null)
            {
                CurrentUser = actual;
            }
        }

        public bool HasRole(string roleCodeOrName)
        {
            if (CurrentUser == null || string.IsNullOrWhiteSpace(roleCodeOrName))
            {
                return false;
            }

            return CurrentUser.UserRoles.Any(ur =>
                ur.Role != null &&
                (string.Equals(ur.Role.Code, roleCodeOrName, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(ur.Role.Name, roleCodeOrName, StringComparison.OrdinalIgnoreCase)));
        }
    }
}