namespace HardwareStore.Services
{
    public interface ISessionService
    {
        Task SetUserSessionAsync(int userId, string userName, bool isAdmin = false);
        void ClearUserSession();
        bool IsUserAuthenticated();
        string GetUserName();
        int? GetUserId();
        bool IsAdmin();
    }
}