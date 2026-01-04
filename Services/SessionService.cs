using Microsoft.AspNetCore.Http;
using System.Text.Json;
using HardwareStore.Models;

namespace HardwareStore.Services
{
    public class SessionService : ISessionService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private const string UserIdKey = "UserId";
        private const string UserNameKey = "UserName";
        private const string IsAdminKey = "IsAdmin";

        public SessionService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task SetUserSessionAsync(int userId, string userName, bool isAdmin = false)
        {
            var session = _httpContextAccessor.HttpContext.Session;
            session.SetInt32(UserIdKey, userId);
            session.SetString(UserNameKey, userName);
            session.SetString(IsAdminKey, isAdmin.ToString());

            await Task.CompletedTask;
        }

        public void ClearUserSession()
        {
            var session = _httpContextAccessor.HttpContext.Session;
            session.Remove(UserIdKey);
            session.Remove(UserNameKey);
            session.Remove(IsAdminKey);
        }

        public bool IsUserAuthenticated()
        {
            var session = _httpContextAccessor.HttpContext.Session;
            return session.GetInt32(UserIdKey).HasValue;
        }

        public string GetUserName()
        {
            var session = _httpContextAccessor.HttpContext.Session;
            return session.GetString(UserNameKey) ?? string.Empty;
        }

        public int? GetUserId()
        {
            var session = _httpContextAccessor.HttpContext.Session;
            return session.GetInt32(UserIdKey);
        }

        public bool IsAdmin()
        {
            var session = _httpContextAccessor.HttpContext.Session;
            var isAdminStr = session.GetString(IsAdminKey);
            return bool.TryParse(isAdminStr, out bool isAdmin) && isAdmin;
        }
    }
}