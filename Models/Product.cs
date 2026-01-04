using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HardwareStore.Models
{
    public class Product
    {
        [Key]
        public int ProductID { get; set; }

        [Required(ErrorMessage = "Название товара обязательно")]
        [MaxLength(255)]
        public string ProductName { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? ProductDescription { get; set; }

        [Required(ErrorMessage = "Категория обязательна")]
        public int CategoryID { get; set; }

        [Required(ErrorMessage = "Бренд обязателен")]
        public int BrandID { get; set; }

        [Required(ErrorMessage = "SKU обязательно")]
        [MaxLength(100)]
        public string SKU { get; set; } = string.Empty;

        [Required(ErrorMessage = "Цена обязательна")]
        [Range(0.01, 1000000, ErrorMessage = "Цена должна быть больше 0")]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }

        [Range(0, 1000000)]
        [Column(TypeName = "decimal(10,2)")]
        public decimal? OldPrice { get; set; }

        [Required]
        public int StockQuantity { get; set; } = 0;

        public int MinStockLevel { get; set; } = 5;

        [Column(TypeName = "decimal(8,3)")]
        public decimal? Weight { get; set; }

        [MaxLength(100)]
        public string? Dimensions { get; set; }

        public int? WarrantyMonths { get; set; }

        [MaxLength(500)]
        public string ImageUrl { get; set; } = "/images/products/default.png";

        public bool IsActive { get; set; } = true;
        public bool IsFeatured { get; set; } = false;

        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime ModifiedDate { get; set; } = DateTime.Now;

        // Навигационные свойства
        public virtual Category? Category { get; set; }
        public virtual Brand? Brand { get; set; }
        public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}