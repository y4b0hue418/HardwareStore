using HardwareStore.Data;
using HardwareStore.Models;
using Microsoft.EntityFrameworkCore;

namespace HardwareStore.Services
{
    public interface IUserService
    {
        Task<User?> GetCurrentUserAsync();
        bool IsUserAuthenticated();
        string? GetUserName();
        int? GetUserId();
    }

    public class UserService : IUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ApplicationDbContext _context;

        public UserService(IHttpContextAccessor httpContextAccessor, ApplicationDbContext context)
        {
            _httpContextAccessor = httpContextAccessor;
            _context = context;
        }

        public async Task<User?> GetCurrentUserAsync()
        {
            var userId = GetUserId();
            if (userId.HasValue)
            {
                return await _context.Users
                    .FirstOrDefaultAsync(u => u.UserID == userId.Value && u.IsActive);
            }
            return null;
        }

        public bool IsUserAuthenticated()
        {
            return _httpContextAccessor.HttpContext?.Session.GetInt32("UserId").HasValue ?? false;
        }

        public string? GetUserName()
        {
            return _httpContextAccessor.HttpContext?.Session.GetString("UserName");
        }

        public int? GetUserId()
        {
            return _httpContextAccessor.HttpContext?.Session.GetInt32("UserId");
        }
    }
}