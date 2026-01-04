using System;
using System.ComponentModel.DataAnnotations;

namespace HardwareStore.Models
{
    public class Cart
    {
        [Key]
        public int CartID { get; set; }

        public int UserID { get; set; }

        [MaxLength(100)]
        public string SessionID { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime ModifiedDate { get; set; } = DateTime.Now;

        // Навигационные свойства
        public User User { get; set; }
        public ICollection<CartItem> CartItems { get; set; }
    }
}