using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HardwareStore.Data;
using HardwareStore.Models;
using HardwareStore.Services;

namespace HardwareStore.Controllers
{
    public class ProductController : BaseController
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ProductController> _logger;

        public ProductController(ApplicationDbContext context, ILogger<ProductController> logger, ISessionService sessionService)
            : base(sessionService)
        {
            _context = context;
            _logger = logger;
        }

        // GET: /Product/Details/{id}
        public async Task<IActionResult> Details(int id)
        {
            SetUserInViewData();

            try
            {
                var product = await _context.Products
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .FirstOrDefaultAsync(p => p.ProductID == id && p.IsActive);

                if (product == null)
                {
                    return NotFound();
                }

                // Похожие товары
                var relatedProducts = await _context.Products
                    .Where(p => p.IsActive && p.StockQuantity > 0 && 
                               (p.CategoryID == product.CategoryID || p.BrandID == product.BrandID) &&
                               p.ProductID != product.ProductID)
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .Take(6)
                    .ToListAsync();

                ViewBag.RelatedProducts = relatedProducts;

                return View(product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Ошибка при загрузке товара {id}");
                return NotFound();
            }
        }
    }
}