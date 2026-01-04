using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HardwareStore.Data;
using HardwareStore.Models;
using HardwareStore.Models.ViewModels;
using HardwareStore.Services;

namespace HardwareStore.Controllers
{
    public class CartController : BaseController
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CartController> _logger;

        public CartController(ApplicationDbContext context, ILogger<CartController> logger, ISessionService sessionService)
            : base(sessionService)
        {
            _context = context;
            _logger = logger;
        }

        // GET: /Cart
        public async Task<IActionResult> Index()
        {
            SetUserInViewData();

            try
            {
                var userId = _sessionService.GetUserId();
                if (userId == null)
                {
                    // Если пользователь не авторизован, показываем пустую корзину
                    return View(new CartViewModel
                    {
                        CartItems = new List<CartItemViewModel>(),
                        TotalAmount = 0
                    });
                }

                // Получаем корзину пользователя
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .ThenInclude(ci => ci.Product)
                    .ThenInclude(p => p.Brand)
                    .FirstOrDefaultAsync(c => c.UserID == userId.Value);

                if (cart == null || !cart.CartItems.Any())
                {
                    return View(new CartViewModel
                    {
                        CartItems = new List<CartItemViewModel>(),
                        TotalAmount = 0
                    });
                }

                var cartItems = cart.CartItems.Select(ci => new CartItemViewModel
                {
                    CartItemID = ci.CartItemID,
                    ProductID = ci.ProductID,
                    ProductName = ci.Product.ProductName,
                    BrandName = ci.Product.Brand?.BrandName ?? "Не указан",
                    Price = ci.Product.Price,
                    Quantity = ci.Quantity,
                    TotalPrice = ci.Product.Price * ci.Quantity,
                    ImageUrl = "/images/products/default.png"
                }).ToList();

                var viewModel = new CartViewModel
                {
                    CartItems = cartItems,
                    TotalAmount = cartItems.Sum(ci => ci.TotalPrice)
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при загрузке корзины");
                return View(new CartViewModel
                {
                    CartItems = new List<CartItemViewModel>(),
                    TotalAmount = 0
                });
            }
        }

        // POST: /Cart/AddToCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            try
            {
                var userId = _sessionService.GetUserId();
                if (userId == null)
                {
                    return Json(new { success = false, message = "Для добавления товаров в корзину необходимо авторизоваться" });
                }

                // Находим или создаем корзину пользователя
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .FirstOrDefaultAsync(c => c.UserID == userId.Value);

                if (cart == null)
                {
                    cart = new Cart
                    {
                        UserID = userId.Value,
                        SessionID = Guid.NewGuid().ToString(),
                        CreatedDate = DateTime.Now,
                        ModifiedDate = DateTime.Now
                    };
                    _context.Carts.Add(cart);
                    await _context.SaveChangesAsync();
                }

                // Проверяем существование товара
                var product = await _context.Products
                    .FirstOrDefaultAsync(p => p.ProductID == request.ProductId && p.IsActive && p.StockQuantity > 0);

                if (product == null)
                {
                    return Json(new { success = false, message = "Товар не найден или отсутствует в наличии" });
                }

                // Проверяем, есть ли уже этот товар в корзине
                var existingCartItem = cart.CartItems.FirstOrDefault(ci => ci.ProductID == request.ProductId);

                if (existingCartItem != null)
                {
                    // Увеличиваем количество
                    existingCartItem.Quantity += request.Quantity;
                    existingCartItem.AddedDate = DateTime.Now;
                }
                else
                {
                    // Добавляем новый товар
                    var cartItem = new CartItem
                    {
                        CartID = cart.CartID,
                        ProductID = request.ProductId,
                        Quantity = request.Quantity,
                        AddedDate = DateTime.Now
                    };
                    _context.CartItems.Add(cartItem);
                }

                await _context.SaveChangesAsync();

                // Получаем обновленное количество товаров в корзине
                var cartItemsCount = await _context.CartItems
                    .Where(ci => ci.CartID == cart.CartID)
                    .SumAsync(ci => ci.Quantity);

                return Json(new
                {
                    success = true,
                    message = "Товар добавлен в корзину",
                    cartItemsCount = cartItemsCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при добавлении товара в корзину");
                return Json(new { success = false, message = "Произошла ошибка при добавлении товара в корзину" });
            }
        }

        // POST: /Cart/UpdateQuantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity([FromBody] UpdateQuantityRequest request)
        {
            try
            {
                var userId = _sessionService.GetUserId();
                if (userId == null)
                {
                    return Json(new { success = false, message = "Необходимо авторизоваться" });
                }

                var cartItem = await _context.CartItems
                    .Include(ci => ci.Cart)
                    .Include(ci => ci.Product)
                    .FirstOrDefaultAsync(ci => ci.CartItemID == request.CartItemId && ci.Cart.UserID == userId.Value);

                if (cartItem == null)
                {
                    return Json(new { success = false, message = "Товар в корзине не найден" });
                }

                if (request.Quantity <= 0)
                {
                    // Удаляем товар из корзины
                    _context.CartItems.Remove(cartItem);
                }
                else
                {
                    // Проверяем доступное количество
                    if (request.Quantity > cartItem.Product.StockQuantity)
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"Доступно только {cartItem.Product.StockQuantity} шт. этого товара"
                        });
                    }

                    cartItem.Quantity = request.Quantity;
                }

                await _context.SaveChangesAsync();

                // Пересчитываем общие суммы
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .ThenInclude(ci => ci.Product)
                    .FirstOrDefaultAsync(c => c.UserID == userId.Value);

                var totalAmount = cart?.CartItems.Sum(ci => ci.Quantity * ci.Product.Price) ?? 0;
                var cartItemsCount = cart?.CartItems.Sum(ci => ci.Quantity) ?? 0;

                return Json(new
                {
                    success = true,
                    totalAmount = totalAmount,
                    cartItemsCount = cartItemsCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обновлении количества товара");
                return Json(new { success = false, message = "Произошла ошибка при обновлении количества" });
            }
        }

        // POST: /Cart/RemoveItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveItem([FromBody] RemoveItemRequest request)
        {
            try
            {
                var userId = _sessionService.GetUserId();
                if (userId == null)
                {
                    return Json(new { success = false, message = "Необходимо авторизоваться" });
                }

                var cartItem = await _context.CartItems
                    .Include(ci => ci.Cart)
                    .FirstOrDefaultAsync(ci => ci.CartItemID == request.CartItemId && ci.Cart.UserID == userId.Value);

                if (cartItem != null)
                {
                    _context.CartItems.Remove(cartItem);
                    await _context.SaveChangesAsync();
                }

                // Пересчитываем общие суммы
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .ThenInclude(ci => ci.Product)
                    .FirstOrDefaultAsync(c => c.UserID == userId.Value);

                var totalAmount = cart?.CartItems.Sum(ci => ci.Quantity * ci.Product.Price) ?? 0;
                var cartItemsCount = cart?.CartItems.Sum(ci => ci.Quantity) ?? 0;

                return Json(new
                {
                    success = true,
                    totalAmount = totalAmount,
                    cartItemsCount = cartItemsCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при удалении товара из корзины");
                return Json(new { success = false, message = "Произошла ошибка при удалении товара" });
            }
        }

        // POST: /Cart/Clear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Clear()
        {
            try
            {
                var userId = _sessionService.GetUserId();
                if (userId == null)
                {
                    return Json(new { success = false, message = "Необходимо авторизоваться" });
                }

                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .FirstOrDefaultAsync(c => c.UserID == userId.Value);

                if (cart != null)
                {
                    _context.CartItems.RemoveRange(cart.CartItems);
                    await _context.SaveChangesAsync();
                }

                return Json(new
                {
                    success = true,
                    message = "Корзина очищена",
                    cartItemsCount = 0
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при очистке корзины");
                return Json(new { success = false, message = "Произошла ошибка при очистке корзины" });
            }
        }
        // GET: /Cart/Checkout
        public IActionResult Checkout()
        {
            SetUserInViewData();
            return View();
        }

        // POST: /Cart/CreateOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrder([FromBody] CheckoutRequest request)
        {
            try
            {
                _logger.LogInformation("Начало оформления заказа");

                var userId = _sessionService.GetUserId();
                if (userId == null)
                {
                    _logger.LogWarning("Пользователь не авторизован при попытке оформления заказа");
                    return Json(new { success = false, message = "Для оформления заказа необходимо авторизоваться" });
                }

                _logger.LogInformation($"Пользователь ID: {userId} оформляет заказ");

                // Получаем корзину пользователя
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .ThenInclude(ci => ci.Product)
                    .FirstOrDefaultAsync(c => c.UserID == userId.Value);

                if (cart == null)
                {
                    _logger.LogWarning($"Корзина не найдена для пользователя {userId}");
                    return Json(new { success = false, message = "Корзина не найдена" });
                }

                if (!cart.CartItems.Any())
                {
                    _logger.LogWarning($"Корзина пуста для пользователя {userId}");
                    return Json(new { success = false, message = "Корзина пуста" });
                }

                _logger.LogInformation($"Найдено {cart.CartItems.Count} товаров в корзине");

                // Проверяем наличие товаров
                foreach (var cartItem in cart.CartItems)
                {
                    _logger.LogInformation($"Товар {cartItem.Product.ProductName}: требуется {cartItem.Quantity}, в наличии {cartItem.Product.StockQuantity}");

                    if (cartItem.Product.StockQuantity < cartItem.Quantity)
                    {
                        _logger.LogWarning($"Недостаточно товара {cartItem.Product.ProductName}");
                        return Json(new
                        {
                            success = false,
                            message = $"Товар '{cartItem.Product.ProductName}' доступен только в количестве {cartItem.Product.StockQuantity} шт."
                        });
                    }
                }

                // Начинаем транзакцию
                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // Создаем заказ
                    var order = new Order
                    {
                        UserID = userId.Value,
                        TotalAmount = cart.CartItems.Sum(ci => ci.Quantity * ci.Product.Price),
                        Status = "Обрабатывается",
                        PaymentMethod = request.PaymentMethod,
                        PaymentStatus = "Ожидает оплаты",
                        Notes = request.Notes,
                        OrderDate = DateTime.Now
                    };

                    _context.Orders.Add(order);
                    await _context.SaveChangesAsync(); // Сохраняем, чтобы получить OrderID

                    _logger.LogInformation($"Создан заказ #{order.OrderNumber} с ID {order.OrderID}");

                    // Создаем элементы заказа
                    foreach (var cartItem in cart.CartItems)
                    {
                        var orderItem = new OrderItem
                        {
                            OrderID = order.OrderID,
                            ProductID = cartItem.ProductID,
                            Quantity = cartItem.Quantity,
                            UnitPrice = cartItem.Product.Price,
                            TotalPrice = cartItem.Quantity * cartItem.Product.Price
                        };

                        _logger.LogInformation($"Создаем OrderItem для товара {cartItem.Product.ProductName}");
                        _context.OrderItems.Add(orderItem);
                    }

                    // Сохраняем элементы заказа
                    await _context.SaveChangesAsync();

                    // ОБНОВЛЯЕМ КОЛИЧЕСТВО ТОВАРОВ ОТДЕЛЬНЫМИ ЗАПРОСАМИ, чтобы избежать конфликта с триггером
                    foreach (var cartItem in cart.CartItems)
                    {
                        // Обновляем количество через прямой SQL запрос
                        var product = cartItem.Product;
                        var newStockQuantity = product.StockQuantity - cartItem.Quantity;

                        await _context.Database.ExecuteSqlRawAsync(
                            "UPDATE Products SET StockQuantity = {0}, ModifiedDate = {1} WHERE ProductID = {2}",
                            newStockQuantity, DateTime.Now, product.ProductID);

                        _logger.LogInformation($"Обновлен запас товара {product.ProductName}: теперь {newStockQuantity} шт.");
                    }

                    // Очищаем корзину
                    _context.CartItems.RemoveRange(cart.CartItems);
                    _logger.LogInformation("Корзина очищена");

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    _logger.LogInformation($"Заказ #{order.OrderNumber} успешно оформлен");

                    return Json(new
                    {
                        success = true,
                        message = "Заказ успешно оформлен!",
                        orderId = order.OrderID,
                        orderNumber = order.OrderNumber
                    });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Ошибка при создании заказа в транзакции");
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Критическая ошибка при оформлении заказа");
                return Json(new
                {
                    success = false,
                    message = $"Произошла ошибка при оформлении заказа: {ex.Message}"
                });
            }
        }
        // GET: /Cart/Orders
        public async Task<IActionResult> Orders()
        {
            SetUserInViewData();

            var userId = _sessionService.GetUserId();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var orders = await _context.Orders
                .Where(o => o.UserID == userId.Value)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // GET: /Cart/OrderDetails/{id}
        public async Task<IActionResult> OrderDetails(int id)
        {
            SetUserInViewData();

            var userId = _sessionService.GetUserId();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .ThenInclude(p => p.Brand)
                .FirstOrDefaultAsync(o => o.OrderID == id && o.UserID == userId.Value);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }
    }

    public class AddToCartRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    public class UpdateQuantityRequest
    {
        public int CartItemId { get; set; }
        public int Quantity { get; set; }
    }

    public class RemoveItemRequest
    {
        public int CartItemId { get; set; }
    }
}