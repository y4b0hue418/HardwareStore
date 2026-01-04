using System;
using System.ComponentModel.DataAnnotations;

namespace HardwareStore.Models
{
    public class CartItem
    {
        [Key]
        public int CartItemID { get; set; }

        public int CartID { get; set; }
        public int ProductID { get; set; }

        [Range(1, 100)]
        public int Quantity { get; set; } = 1;

        public DateTime AddedDate { get; set; } = DateTime.Now;

        // Навигационные свойства
        public Cart Cart { get; set; }
        public Product Product { get; set; }
    }
}