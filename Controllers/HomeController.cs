using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HardwareStore.Data;
using HardwareStore.Models;
using HardwareStore.Services;

namespace HardwareStore.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger, ISessionService sessionService)
            : base(sessionService)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            SetUserInViewData(); // Теперь работает корректно

            try
            {
                

                var featuredProducts = await _context.Products
                    .Where(p => p.IsFeatured && p.IsActive && p.StockQuantity > 0)
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .Take(8)
                    .ToListAsync();

                var categories = await _context.Categories
                    .Where(c => c.IsActive && c.ParentCategoryID == null)
                    .Include(c => c.ChildCategories)
                    .Take(6)
                    .ToListAsync();

                var viewModel = new HomeViewModel
                {
                    FeaturedProducts = featuredProducts ?? new List<Product>(),
                    Categories = categories ?? new List<Category>()
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при загрузке данных для главной страницы");

                var viewModel = new HomeViewModel
                {
                    FeaturedProducts = new List<Product>(),
                    Categories = new List<Category>()
                };

                return View(viewModel);
            }
        }

        public IActionResult Privacy()
        {
            SetUserInViewData();
            return View();
        }

        public IActionResult Catalog()
        {
            SetUserInViewData();
            return View();
        }

        
    }

    public class HomeViewModel
    {
        public List<Product> FeaturedProducts { get; set; } = new List<Product>();
        public List<Category> Categories { get; set; } = new List<Category>();
    }
}