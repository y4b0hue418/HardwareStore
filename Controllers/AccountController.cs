using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HardwareStore.Data;
using HardwareStore.Models;
using HardwareStore.Models.ViewModels;
using HardwareStore.Services;
using System.Security.Cryptography;
using System.Text;

namespace HardwareStore.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AccountController> _logger;
        private readonly ISessionService _sessionService;

        public AccountController(ApplicationDbContext context, ILogger<AccountController> logger, ISessionService sessionService)
        {
            _context = context;
            _logger = logger;
            _sessionService = sessionService;
        }

        // GET: /Account/CheckAuth
        [HttpGet]
        public IActionResult CheckAuth()
        {
            var isAuthenticated = _sessionService.IsUserAuthenticated();
            var userName = _sessionService.GetUserName();
            var isAdmin = _sessionService.IsAdmin();

            return Json(new
            {
                isAuthenticated = isAuthenticated,
                userName = userName,
                isAdmin = isAdmin
            });
        }

        // POST: /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)) });
            }

            try
            {
                // Проверяем, существует ли пользователь с таким email
                if (await _context.Users.AnyAsync(u => u.Email == model.Email))
                {
                    return Json(new { success = false, errors = new[] { "Пользователь с таким email уже существует" } });
                }

                // Создаем нового пользователя
                var user = new User
                {
                    FirstName = model.FirstName,
                    Email = model.Email,
                    PasswordHash = HashPassword(model.Password),
                    RegistrationDate = DateTime.Now,
                    LastLogin = null,
                    IsActive = true,
                    IsAdmin = false
                };

                // Сохраняем в базу данных
                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Устанавливаем сессию пользователя
                await _sessionService.SetUserSessionAsync(user.UserID, user.FirstName, user.IsAdmin);

                _logger.LogInformation($"Новый пользователь зарегистрирован: {user.Email}");

                return Json(new
                {
                    success = true,
                    message = "Регистрация успешно завершена!",
                    userName = user.FirstName,
                    isAdmin = user.IsAdmin
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при регистрации пользователя");
                return Json(new { success = false, errors = new[] { "Произошла ошибка при регистрации. Попробуйте позже." } });
            }
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)) });
            }

            try
            {
                // Ищем пользователя по email ИЛИ по FirstName
                var user = await _context.Users
                    .FirstOrDefaultAsync(u =>
                        (u.Email == model.Login || u.FirstName == model.Login) &&
                        u.IsActive);

                if (user == null)
                {
                    return Json(new { success = false, errors = new[] { "Неверный логин или пароль" } });
                }

                // Проверяем пароль
                if (!VerifyPassword(model.Password, user.PasswordHash))
                {
                    _logger.LogWarning($"Неверный пароль для пользователя: {user.Email}");
                    return Json(new { success = false, errors = new[] { "Неверный логин или пароль" } });
                }

                // Обновляем время последнего входа
                user.LastLogin = DateTime.Now;
                await _context.SaveChangesAsync();

                // Устанавливаем сессию пользователя
                await _sessionService.SetUserSessionAsync(user.UserID, user.FirstName, user.IsAdmin);

                _logger.LogInformation($"Пользователь вошел в систему: {user.Email} (логин: {model.Login}, admin: {user.IsAdmin})");

                return Json(new
                {
                    success = true,
                    message = "Вход выполнен успешно!",
                    userName = user.FirstName,
                    isAdmin = user.IsAdmin
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при входе пользователя");
                return Json(new { success = false, errors = new[] { "Произошла ошибка при входе. Попробуйте позже." } });
            }
        }

        // POST: /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            _sessionService.ClearUserSession();

            return Json(new { success = true, message = "Выход выполнен успешно!" });
        }

        // Вспомогательные методы для работы с паролями
        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        private bool VerifyPassword(string password, string storedHash)
        {
            try
            {
                // Если хеш в формате Base64 (наш метод)
                var hash = HashPassword(password);
                if (hash == storedHash)
                    return true;

                // Если хеш в формате HEX (как в базе данных)
                using var sha256 = SHA256.Create();
                var bytes = Encoding.UTF8.GetBytes(password);
                var hashBytes = sha256.ComputeHash(bytes);
                var hexHash = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();

                if (storedHash.ToLower() == hexHash)
                    return true;

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при проверке пароля");
                return false;
            }
        }
    }
}