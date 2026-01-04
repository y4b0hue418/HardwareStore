using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HardwareStore.Data;
using HardwareStore.Models;
using HardwareStore.Models.ViewModels;
using HardwareStore.Services;

namespace HardwareStore.Controllers
{
    public class CatalogController : BaseController
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CatalogController> _logger;
        private const int PAGE_SIZE = 18;

        public CatalogController(ApplicationDbContext context, ILogger<CatalogController> logger, ISessionService sessionService)
            : base(sessionService)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index(int page = 1)
        {
            SetUserInViewData();

            try
            {
                var totalProducts = await _context.Products
                    .CountAsync(p => p.IsActive && p.StockQuantity > 0);

                var products = await _context.Products
                    .Where(p => p.IsActive && p.StockQuantity > 0)
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .OrderBy(p => p.ProductID)
                    .Skip((page - 1) * PAGE_SIZE)
                    .Take(PAGE_SIZE)
                    .ToListAsync();

                var categories = await _context.Categories
                    .Where(c => c.IsActive)
                    .ToListAsync();

                var brands = await _context.Brands
                    .Where(b => b.IsActive)
                    .ToListAsync();

                var viewModel = new CatalogViewModel
                {
                    Products = products,
                    Categories = categories,
                    Brands = brands,
                    CurrentPage = page,
                    TotalPages = (int)Math.Ceiling(totalProducts / (double)PAGE_SIZE),
                    TotalProducts = totalProducts
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при загрузке каталога");
                return View(new CatalogViewModel
                {
                    Products = new List<Product>(),
                    Categories = new List<Category>(),
                    Brands = new List<Brand>(),
                    CurrentPage = 1,
                    TotalPages = 1,
                    TotalProducts = 0
                });
            }
        }

        // GET: /Catalog/LoadMore
        [HttpGet]
        public async Task<IActionResult> LoadMore(int page = 1, int? categoryId = null, int? brandId = null, decimal? minPrice = null, decimal? maxPrice = null)
        {
            try
            {
                var query = _context.Products
                    .Where(p => p.IsActive && p.StockQuantity > 0)
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .AsQueryable();

                // Применяем фильтры с проверкой на null
                if (categoryId.HasValue && categoryId.Value > 0)
                {
                    query = query.Where(p => p.CategoryID == categoryId.Value);
                }

                if (brandId.HasValue && brandId.Value > 0)
                {
                    query = query.Where(p => p.BrandID == brandId.Value);
                }

                if (minPrice.HasValue)
                {
                    query = query.Where(p => p.Price >= minPrice.Value);
                }

                if (maxPrice.HasValue)
                {
                    query = query.Where(p => p.Price <= maxPrice.Value);
                }

                var products = await query
                    .OrderBy(p => p.ProductID)
                    .Skip((page - 1) * PAGE_SIZE)
                    .Take(PAGE_SIZE)
                    .ToListAsync();

                var hasMore = products.Count == PAGE_SIZE;
                int? nextPage = hasMore ? page + 1 : (int?)null; // Явное указание типа

                return Json(new
                {
                    success = true,
                    products = products.Select(p => new {
                        id = p.ProductID,
                        name = p.ProductName,
                        category = p.Category?.CategoryName ?? "Без категории",
                        categoryId = p.CategoryID,
                        brand = p.Brand?.BrandName ?? "Без бренда",
                        brandId = p.BrandID,
                        price = p.Price,
                        oldPrice = p.OldPrice,
                        description = p.ProductDescription ?? "Описание отсутствует",
                        imageUrl = p.ImageUrl,
                        stockQuantity = p.StockQuantity,
                        isFeatured = p.IsFeatured
                    }),
                    hasMore = hasMore,
                    nextPage = nextPage
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при загрузке дополнительных товаров");
                return Json(new { success = false, message = "Ошибка при загрузке товаров" });
            }
        }

        // GET: /Catalog/Search
        [HttpGet]
        public async Task<IActionResult> Search(string query)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
            {
                return Json(new List<object>());
            }

            var products = await _context.Products
                .Where(p => p.IsActive &&
                           (p.ProductName.Contains(query) ||
                            p.ProductDescription.Contains(query) ||
                            p.SKU.Contains(query)))
                .Select(p => new
                {
                    productID = p.ProductID,
                    productName = p.ProductName,
                    price = p.Price,
                    sku = p.SKU,
                    imageUrl = p.ImageUrl
                })
                .Take(10)
                .ToListAsync();

            return Json(products);
        }
        // GET: /Catalog/Diagnostics
        [HttpGet]
        public async Task<IActionResult> Diagnostics()
        {
            try
            {
                var totalProducts = await _context.Products.CountAsync();
                var activeProducts = await _context.Products.CountAsync(p => p.IsActive);
                var inStockProducts = await _context.Products.CountAsync(p => p.StockQuantity > 0);
                var activeInStockProducts = await _context.Products.CountAsync(p => p.IsActive && p.StockQuantity > 0);

                var sampleProducts = await _context.Products
                    .Take(5)
                    .Select(p => new {
                        p.ProductID,
                        p.ProductName,
                        p.IsActive,
                        p.StockQuantity,
                        p.ImageUrl,
                        p.CategoryID,
                        p.BrandID
                    })
                    .ToListAsync();

                return Json(new
                {
                    totalProducts,
                    activeProducts,
                    inStockProducts,
                    activeInStockProducts,
                    sampleProducts,
                    message = "Диагностика базы данных"
                });
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }

        // GET: /Catalog/Filter
        [HttpGet]
        public async Task<IActionResult> Filter([FromQuery] CatalogFilterModel filter, int page = 1)
        {
            try
            {
                var query = _context.Products
                    .Where(p => p.IsActive && p.StockQuantity > 0)
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .AsQueryable();

                // Применяем фильтры с проверкой на null
                if (filter.CategoryId.HasValue && filter.CategoryId.Value > 0)
                {
                    query = query.Where(p => p.CategoryID == filter.CategoryId.Value);
                }

                if (filter.BrandId.HasValue && filter.BrandId.Value > 0)
                {
                    query = query.Where(p => p.BrandID == filter.BrandId.Value);
                }

                if (filter.MinPrice.HasValue)
                {
                    query = query.Where(p => p.Price >= filter.MinPrice.Value);
                }

                if (filter.MaxPrice.HasValue)
                {
                    query = query.Where(p => p.Price <= filter.MaxPrice.Value);
                }

                if (!string.IsNullOrEmpty(filter.SearchTerm))
                {
                    query = query.Where(p => p.ProductName.Contains(filter.SearchTerm) ||
                                           p.ProductDescription.Contains(filter.SearchTerm));
                }

                var totalProducts = await query.CountAsync();
                var products = await query
                    .OrderBy(p => p.ProductID)
                    .Skip((page - 1) * PAGE_SIZE)
                    .Take(PAGE_SIZE)
                    .ToListAsync();

                var totalPages = (int)Math.Ceiling(totalProducts / (double)PAGE_SIZE);

                return Json(new
                {
                    success = true,
                    products = products.Select(p => new {
                        id = p.ProductID,
                        name = p.ProductName,
                        category = p.Category?.CategoryName ?? "Без категории",
                        categoryId = p.CategoryID,
                        brand = p.Brand?.BrandName ?? "Без бренда",
                        brandId = p.BrandID,
                        price = p.Price,
                        description = p.ProductDescription ?? "Описание отсутствует",
                        imageUrl = p.ImageUrl,
                        oldPrice = p.OldPrice,
                        stockQuantity = p.StockQuantity,
                        isFeatured = p.IsFeatured
                    }),
                    totalProducts = totalProducts,
                    totalPages = totalPages,
                    currentPage = page
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при фильтрации товаров");
                return Json(new { success = false, message = "Ошибка при фильтрации товаров" });
            }
        }
    }
}