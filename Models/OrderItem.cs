using System.ComponentModel.DataAnnotations;

namespace HardwareStore.Models
{
    public class OrderItem
    {
        [Key]
        public int OrderItemID { get; set; }

        public int OrderID { get; set; }
        public int ProductID { get; set; }

        [Required]
        [Range(1, 1000)]
        public int Quantity { get; set; }

        [Required]
        [Range(0.01, 100000)]
        public decimal UnitPrice { get; set; }

        [Required]
        [Range(0.01, 1000000)]
        public decimal TotalPrice { get; set; }

        // Навигационные свойства
        public Order? Order { get; set; }
        public Product? Product { get; set; }
    }
}