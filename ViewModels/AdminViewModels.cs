using System.ComponentModel.DataAnnotations;

namespace HardwareStore.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalOrders { get; set; }
        public int TotalUsers { get; set; }
        public int PendingOrders { get; set; }
        public List<OrderViewModel> RecentOrders { get; set; } = new List<OrderViewModel>();
    }

    public class OrderViewModel
    {
        public int OrderID { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class ProductEditViewModel
    {
        public int ProductID { get; set; }

        [Required(ErrorMessage = "Название товара обязательно")]
        [StringLength(255, ErrorMessage = "Название не может превышать 255 символов")]
        public string ProductName { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Описание не может превышать 1000 символов")]
        public string ProductDescription { get; set; } = string.Empty;

        [Required(ErrorMessage = "Категория обязательна")]
        public int CategoryID { get; set; }

        [Required(ErrorMessage = "Бренд обязателен")]
        public int BrandID { get; set; }

        [Required(ErrorMessage = "SKU обязательно")]
        [StringLength(100, ErrorMessage = "SKU не может превышать 100 символов")]
        public string SKU { get; set; } = string.Empty;

        [Required(ErrorMessage = "Цена обязательна")]
        [Range(0.01, 1000000, ErrorMessage = "Цена должна быть больше 0")]
        public decimal Price { get; set; }

        public decimal? OldPrice { get; set; }

        [Required(ErrorMessage = "Количество обязательно")]
        [Range(0, 10000, ErrorMessage = "Количество должно быть от 0 до 10000")]
        public int StockQuantity { get; set; }

        [Range(0, 1000, ErrorMessage = "Минимальный запас должен быть от 0 до 1000")]
        public int MinStockLevel { get; set; } = 5;

        public decimal? Weight { get; set; }

        [StringLength(100, ErrorMessage = "Размеры не могут превышать 100 символов")]
        public string? Dimensions { get; set; }

        [Range(0, 120, ErrorMessage = "Гарантия должна быть от 0 до 120 месяцев")]
        public int? WarrantyMonths { get; set; }

        public string? ImageUrl { get; set; }

        public bool IsActive { get; set; } = true;
        public bool IsFeatured { get; set; }

        // Списки для выбора
        public List<Category> Categories { get; set; } = new List<Category>();
        public List<Brand> Brands { get; set; } = new List<Brand>();
    }
}