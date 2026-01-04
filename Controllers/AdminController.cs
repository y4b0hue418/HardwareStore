using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HardwareStore.Data;
using HardwareStore.Models;
using HardwareStore.Models.ViewModels;
using HardwareStore.Services;

namespace HardwareStore.Controllers
{
    public class AdminController : BaseController
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminController> _logger;
        private readonly IWebHostEnvironment _environment;

        public AdminController(ApplicationDbContext context, ILogger<AdminController> logger, 
            ISessionService sessionService, IWebHostEnvironment environment)
            : base(sessionService)
        {
            _context = context;
            _logger = logger;
            _environment = environment;
        }

        // GET: /Admin
        public async Task<IActionResult> Index()
        {
            if (!_sessionService.IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            SetUserInViewData();

            try
            {
                var dashboardStats = new AdminDashboardViewModel
                {
                    TotalProducts = await _context.Products.CountAsync(),
                    TotalOrders = await _context.Orders.CountAsync(),
                    TotalUsers = await _context.Users.CountAsync(),
                    PendingOrders = await _context.Orders.CountAsync(o => o.Status == "Pending"),
                    RecentOrders = await _context.Orders
                        .Include(o => o.User)
                        .OrderByDescending(o => o.OrderDate)
                        .Take(10)
                        .Select(o => new OrderViewModel
                        {
                            OrderID = o.OrderID,
                            OrderNumber = o.OrderNumber,
                            UserName = o.User.FirstName,
                            OrderDate = o.OrderDate,
                            TotalAmount = o.TotalAmount,
                            Status = o.Status
                        })
                        .ToListAsync()
                };

                return View(dashboardStats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при загрузке админ-панели");
                return View(new AdminDashboardViewModel());
            }
        }

        #region Управление товарами

        // GET: /Admin/Products
        public async Task<IActionResult> Products(string search = "")
        {
            if (!_sessionService.IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            SetUserInViewData();

            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.ProductName.Contains(search) || p.SKU.Contains(search));
            }

            var products = await query
                .OrderBy(p => p.ProductName)
                .ToListAsync();

            ViewBag.SearchQuery = search;
            return View(products);
        }

        // GET: /Admin/AddProduct
        public async Task<IActionResult> AddProduct()
        {
            if (!_sessionService.IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            SetUserInViewData();

            var viewModel = new ProductEditViewModel
            {
                Categories = await _context.Categories.Where(c => c.IsActive).ToListAsync(),
                Brands = await _context.Brands.Where(b => b.IsActive).ToListAsync()
            };

            return View("EditProduct", viewModel);
        }

        // GET: /Admin/EditProduct/{id}
        public async Task<IActionResult> EditProduct(int id)
        {
            if (!_sessionService.IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            SetUserInViewData();

            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .FirstOrDefaultAsync(p => p.ProductID == id);

            if (product == null)
            {
                return NotFound();
            }

            var viewModel = new ProductEditViewModel
            {
                ProductID = product.ProductID,
                ProductName = product.ProductName,
                ProductDescription = product.ProductDescription,
                CategoryID = product.CategoryID,
                BrandID = product.BrandID,
                SKU = product.SKU,
                Price = product.Price,
                OldPrice = product.OldPrice,
                StockQuantity = product.StockQuantity,
                MinStockLevel = product.MinStockLevel,
                Weight = product.Weight,
                Dimensions = product.Dimensions,
                WarrantyMonths = product.WarrantyMonths,
                ImageUrl = product.ImageUrl,
                IsActive = product.IsActive,
                IsFeatured = product.IsFeatured,
                Categories = await _context.Categories.Where(c => c.IsActive).ToListAsync(),
                Brands = await _context.Brands.Where(b => b.IsActive).ToListAsync()
            };

            return View(viewModel);
        }

        // POST: /Admin/SaveProduct
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveProduct(ProductEditViewModel model, IFormFile? imageFile)
        {
            if (!_sessionService.IsAdmin())
            {
                return Json(new { success = false, message = "Доступ запрещен" });
            }

            try
            {
                // Базовая валидация
                if (string.IsNullOrWhiteSpace(model.ProductName))
                {
                    return Json(new { success = false, message = "Название товара обязательно" });
                }

                if (string.IsNullOrWhiteSpace(model.SKU))
                {
                    return Json(new { success = false, message = "SKU обязательно" });
                }

                if (model.CategoryID <= 0)
                {
                    return Json(new { success = false, message = "Категория обязательна" });
                }

                if (model.BrandID <= 0)
                {
                    return Json(new { success = false, message = "Бренд обязателен" });
                }

                if (model.Price <= 0)
                {
                    return Json(new { success = false, message = "Цена должна быть больше 0" });
                }

                // Обработка изображения
                string imageUrl = model.ImageUrl ?? "/images/products/default.png";

                if (imageFile != null && imageFile.Length > 0)
                {
                    try
                    {
                        var uploadsFolder = Path.Combine(_environment.WebRootPath, "images", "products");
                        if (!Directory.Exists(uploadsFolder))
                        {
                            Directory.CreateDirectory(uploadsFolder);
                        }

                        var fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                        var filePath = Path.Combine(uploadsFolder, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await imageFile.CopyToAsync(stream);
                        }

                        imageUrl = "/images/products/" + fileName;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Ошибка при загрузке изображения, используется изображение по умолчанию");
                        // Продолжаем с изображением по умолчанию
                    }
                }

                if (model.ProductID == 0)
                {
                    // Создание нового товара
                    return await CreateNewProduct(model, imageUrl);
                }
                else
                {
                    // Обновление существующего товара
                    return await UpdateExistingProduct(model, imageUrl);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Критическая ошибка при сохранении товара");
                return Json(new
                {
                    success = false,
                    message = $"Произошла ошибка при сохранении товара: {ex.Message}"
                });
            }
        }

        private async Task<IActionResult> CreateNewProduct(ProductEditViewModel model, string imageUrl)
        {
            // Проверяем уникальность SKU
            var existingProduct = await _context.Products
                .FirstOrDefaultAsync(p => p.SKU == model.SKU.Trim());

            if (existingProduct != null)
            {
                return Json(new { success = false, message = "Товар с таким SKU уже существует" });
            }

            // Проверяем существование категории и бренда
            var categoryExists = await _context.Categories.AnyAsync(c => c.CategoryID == model.CategoryID);
            var brandExists = await _context.Brands.AnyAsync(b => b.BrandID == model.BrandID);

            if (!categoryExists)
            {
                return Json(new { success = false, message = "Выбранная категория не существует" });
            }

            if (!brandExists)
            {
                return Json(new { success = false, message = "Выбранный бренд не существует" });
            }

            var product = new Product
            {
                ProductName = model.ProductName.Trim(),
                ProductDescription = string.IsNullOrWhiteSpace(model.ProductDescription) ? null : model.ProductDescription.Trim(),
                CategoryID = model.CategoryID,
                BrandID = model.BrandID,
                SKU = model.SKU.Trim(),
                Price = model.Price,
                OldPrice = model.OldPrice > 0 ? model.OldPrice : null,
                StockQuantity = model.StockQuantity,
                MinStockLevel = model.MinStockLevel,
                Weight = model.Weight > 0 ? model.Weight : null,
                Dimensions = string.IsNullOrWhiteSpace(model.Dimensions) ? null : model.Dimensions.Trim(),
                WarrantyMonths = model.WarrantyMonths > 0 ? model.WarrantyMonths : null,
                ImageUrl = imageUrl,
                IsActive = model.IsActive,
                IsFeatured = model.IsFeatured,
                CreatedDate = DateTime.Now,
                ModifiedDate = DateTime.Now
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Товар успешно добавлен" });
        }

        private async Task<IActionResult> UpdateExistingProduct(ProductEditViewModel model, string imageUrl)
        {
            try
            {
                // Получаем товар без отслеживания изменений
                var product = await _context.Products
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.ProductID == model.ProductID);

                if (product == null)
                {
                    return Json(new { success = false, message = "Товар не найден" });
                }

                // Проверяем уникальность SKU
                var skuExists = await _context.Products
                    .AnyAsync(p => p.SKU == model.SKU.Trim() && p.ProductID != model.ProductID);
                if (skuExists)
                {
                    return Json(new { success = false, message = "Товар с таким SKU уже существует" });
                }

                // Создаем новый объект для обновления
                var updatedProduct = new Product
                {
                    ProductID = model.ProductID,
                    ProductName = model.ProductName.Trim(),
                    ProductDescription = string.IsNullOrWhiteSpace(model.ProductDescription) ? null : model.ProductDescription.Trim(),
                    CategoryID = model.CategoryID,
                    BrandID = model.BrandID,
                    SKU = model.SKU.Trim(),
                    Price = model.Price,
                    OldPrice = model.OldPrice > 0 ? model.OldPrice : null,
                    StockQuantity = model.StockQuantity,
                    MinStockLevel = model.MinStockLevel,
                    Weight = model.Weight > 0 ? model.Weight : null,
                    Dimensions = string.IsNullOrWhiteSpace(model.Dimensions) ? null : model.Dimensions.Trim(),
                    WarrantyMonths = model.WarrantyMonths > 0 ? model.WarrantyMonths : null,
                    ImageUrl = imageUrl,
                    IsActive = model.IsActive,
                    IsFeatured = model.IsFeatured,
                    CreatedDate = product.CreatedDate,
                    ModifiedDate = DateTime.Now
                };

                // Обновляем через контекст с явным указанием измененных полей
                _context.Products.Attach(updatedProduct);
                _context.Entry(updatedProduct).State = EntityState.Modified;

                // Исключаем поля, которые не должны обновляться
                _context.Entry(updatedProduct).Property(x => x.CreatedDate).IsModified = false;

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Товар успешно обновлен" });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Ошибка базы данных при обновлении товара");

                // Если все еще есть ошибка с триггером, используем резервный метод
                return await UpdateProductWithRawSql(model, imageUrl);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обновлении товара");
                return Json(new { success = false, message = "Ошибка при обновлении товара: " + ex.Message });
            }
        }

        // Резервный метод с использованием сырого SQL
        private async Task<IActionResult> UpdateProductWithRawSql(ProductEditViewModel model, string imageUrl)
        {
            try
            {
                // Простой SQL запрос без сложных параметров
                var sql = @"
            UPDATE Products 
            SET 
                ProductName = @p0,
                CategoryID = @p1,
                BrandID = @p2,
                SKU = @p3,
                Price = @p4,
                StockQuantity = @p5,
                ImageUrl = @p6,
                IsActive = @p7,
                IsFeatured = @p8,
                ModifiedDate = @p9
            WHERE ProductID = @p10";

                var result = await _context.Database.ExecuteSqlRawAsync(sql,
                    model.ProductName.Trim(),
                    model.CategoryID,
                    model.BrandID,
                    model.SKU.Trim(),
                    model.Price,
                    model.StockQuantity,
                    imageUrl,
                    model.IsActive,
                    model.IsFeatured,
                    DateTime.Now,
                    model.ProductID);

                if (result > 0)
                {
                    return Json(new { success = true, message = "Товар успешно обновлен" });
                }
                else
                {
                    return Json(new { success = false, message = "Товар не найден" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обновлении товара через резервный метод");
                return Json(new { success = false, message = "Критическая ошибка при обновлении товара" });
            }
        }
        // GET: /Admin/TestDbConnection
        public async Task<IActionResult> TestDbConnection()
        {
            try
            {
                // Проверяем подключение к базе
                var canConnect = await _context.Database.CanConnectAsync();

                // Проверяем существование таблиц
                var productsCount = await _context.Products.CountAsync();
                var categoriesCount = await _context.Categories.CountAsync();
                var brandsCount = await _context.Brands.CountAsync();

                return Json(new
                {
                    success = true,
                    databaseConnected = canConnect,
                    productsCount = productsCount,
                    categoriesCount = categoriesCount,
                    brandsCount = brandsCount
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    error = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }
        // POST: /Admin/DeleteProduct
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            if (!_sessionService.IsAdmin())
            {
                return Json(new { success = false, message = "Доступ запрещен" });
            }

            try
            {
                // Сначала проверяем существование товара
                var productExists = await _context.Products
                    .AsNoTracking()
                    .AnyAsync(p => p.ProductID == id);

                if (!productExists)
                {
                    return Json(new { success = false, message = "Товар не найден" });
                }

                // Пытаемся удалить через прямое SQL
                var result = await _context.Database.ExecuteSqlRawAsync(
                    "DELETE FROM Products WHERE ProductID = {0}", id);

                if (result > 0)
                {
                    return Json(new { success = true, message = "Товар успешно удален" });
                }
                else
                {
                    // Если удаление не сработало, деактивируем товар
                    await _context.Database.ExecuteSqlRawAsync(
                        "UPDATE Products SET IsActive = 0 WHERE ProductID = {0}", id);

                    return Json(new
                    {
                        success = true,
                        message = "Товар деактивирован (нельзя удалить из-за связанных записей)"
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при удалении товара с ID: {ProductId}", id);

                // В случае ошибки деактивируем товар
                try
                {
                    await _context.Database.ExecuteSqlRawAsync(
                        "UPDATE Products SET IsActive = 0 WHERE ProductID = {0}", id);

                    return Json(new
                    {
                        success = true,
                        message = "Товар деактивирован из-за ошибки удаления"
                    });
                }
                catch
                {
                    return Json(new
                    {
                        success = false,
                        message = "Не удалось удалить или деактивировать товар"
                    });
                }
            }
        }

        #endregion

        #region Управление заказами

        // GET: /Admin/Orders
        public async Task<IActionResult> Orders(string search = "")
        {
            if (!_sessionService.IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            SetUserInViewData();

            var query = _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(o => o.OrderNumber.Contains(search));
            }

            var orders = await query
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            ViewBag.SearchQuery = search;
            return View(orders);
        }

        // GET: /Admin/OrderDetails/{id}
        public async Task<IActionResult> OrderDetails(int id)
        {
            if (!_sessionService.IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            SetUserInViewData();

            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // POST: /Admin/UpdateOrderStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus([FromBody] UpdateOrderStatusRequest request)
        {
            if (!_sessionService.IsAdmin())
            {
                return Json(new { success = false, message = "Доступ запрещен" });
            }

            try
            {
                var order = await _context.Orders.FindAsync(request.orderId);
                if (order == null)
                {
                    return Json(new { success = false, message = "Заказ не найден" });
                }

                order.Status = request.status;

                // Если статус "Завершен", меняем статус оплаты на "Оплачен"
                if (request.status == "Completed")
                {
                    order.PaymentStatus = "Оплачен";
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Статус заказа обновлен" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обновлении статуса заказа");
                return Json(new { success = false, message = "Произошла ошибка при обновлении статуса" });
            }
        }

        public class UpdateOrderStatusRequest
        {
            public int orderId { get; set; }
            public string status { get; set; } = string.Empty;
        }

        #endregion

        #region Управление пользователями

        // GET: /Admin/Users
        public async Task<IActionResult> Users(string search = "")
        {
            if (!_sessionService.IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            SetUserInViewData();

            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(u => u.FirstName.Contains(search) || u.Email.Contains(search));
            }

            var users = await query
                .OrderBy(u => u.FirstName)
                .ToListAsync();

            ViewBag.SearchQuery = search;
            return View(users);
        }

        // GET: /Admin/UserDetails/{id}
        public async Task<IActionResult> UserDetails(int id)
        {
            if (!_sessionService.IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            SetUserInViewData();

            var user = await _context.Users
                .Include(u => u.Orders)
                .ThenInclude(o => o.OrderItems)
                .FirstOrDefaultAsync(u => u.UserID == id);

            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // POST: /Admin/UpdateUserStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUserStatus([FromBody] UpdateUserStatusRequest request)
        {
            if (!_sessionService.IsAdmin())
            {
                return Json(new { success = false, message = "Доступ запрещен" });
            }

            try
            {
                var user = await _context.Users.FindAsync(request.userId);
                if (user == null)
                {
                    return Json(new { success = false, message = "Пользователь не найден" });
                }

                user.IsActive = request.isActive;
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Статус пользователя обновлен" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обновлении статуса пользователя");
                return Json(new { success = false, message = "Произошла ошибка при обновлении статуса" });
            }
        }

        public class UpdateUserStatusRequest
        {
            public int userId { get; set; }
            public bool isActive { get; set; }
        }

        #endregion

        #region Управление категориями

        // GET: /Admin/Categories
        public async Task<IActionResult> Categories(string search = "")
        {
            if (!_sessionService.IsAdmin())
            {
                return RedirectToAction("Index", "Home");
            }

            SetUserInViewData();

            var query = _context.Categories
                .Include(c => c.ParentCategory)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(c => c.CategoryName.Contains(search));
            }

            var categories = await query
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.CategoryName)
                .ToListAsync();

            ViewBag.SearchQuery = search;
            ViewBag.AllCategories = await _context.Categories.Where(c => c.IsActive).ToListAsync();
            return View(categories);
        }

        // POST: /Admin/SaveCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCategory([FromBody] CategorySaveRequest request)
        {
            if (!_sessionService.IsAdmin())
            {
                return Json(new { success = false, message = "Доступ запрещен" });
            }

            try
            {
                if (string.IsNullOrEmpty(request.CategoryName?.Trim()))
                {
                    return Json(new { success = false, message = "Название категории обязательно" });
                }

                if (request.CategoryID == 0)
                {
                    // Новая категория
                    var category = new Category
                    {
                        CategoryName = request.CategoryName.Trim(),
                        CategoryDescription = request.CategoryDescription?.Trim(),
                        ParentCategoryID = request.ParentCategoryID > 0 ? request.ParentCategoryID : null,
                        SortOrder = request.SortOrder,
                        IsActive = request.IsActive
                    };

                    _context.Categories.Add(category);
                    await _context.SaveChangesAsync();

                    return Json(new { success = true, message = "Категория успешно добавлена" });
                }
                else
                {
                    // Редактирование существующей категории
                    var category = await _context.Categories.FindAsync(request.CategoryID);
                    if (category == null)
                    {
                        return Json(new { success = false, message = "Категория не найдена" });
                    }

                    category.CategoryName = request.CategoryName.Trim();
                    category.CategoryDescription = request.CategoryDescription?.Trim();
                    category.ParentCategoryID = request.ParentCategoryID > 0 ? request.ParentCategoryID : null;
                    category.SortOrder = request.SortOrder;
                    category.IsActive = request.IsActive;

                    await _context.SaveChangesAsync();

                    return Json(new { success = true, message = "Категория успешно обновлена" });
                }
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Ошибка базы данных при сохранении категории");
                return Json(new { success = false, message = "Ошибка базы данных. Проверьте корректность данных." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при сохранении категории");
                return Json(new { success = false, message = "Произошла ошибка при сохранении категории: " + ex.Message });
            }
        }

        // POST: /Admin/DeleteCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory([FromBody] DeleteCategoryRequest request)
        {
            if (!_sessionService.IsAdmin())
            {
                return Json(new { success = false, message = "Доступ запрещен" });
            }

            try
            {
                var category = await _context.Categories
                    .Include(c => c.Products)
                    .Include(c => c.ChildCategories)
                    .FirstOrDefaultAsync(c => c.CategoryID == request.Id);

                if (category == null)
                {
                    return Json(new { success = false, message = "Категория не найдена" });
                }

                // Проверяем, есть ли связанные товары или подкатегории
                if (category.Products.Any())
                {
                    return Json(new { success = false, message = "Невозможно удалить категорию: есть связанные товары" });
                }

                if (category.ChildCategories.Any())
                {
                    return Json(new { success = false, message = "Невозможно удалить категорию: есть подкатегории" });
                }

                _context.Categories.Remove(category);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Категория успешно удалена" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при удалении категории");
                return Json(new { success = false, message = "Произошла ошибка при удалении категории" });
            }
        }

        #endregion
    }

    // Модели для запросов
    public class CategorySaveRequest
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? CategoryDescription { get; set; }
        public int? ParentCategoryID { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class DeleteCategoryRequest
    {
        public int Id { get; set; }
    }
}