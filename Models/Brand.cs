using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HardwareStore.Models
{
    public class Brand
    {
        [Key]
        public int BrandID { get; set; }

        [Required]
        [MaxLength(100)]
        public string BrandName { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? BrandDescription { get; set; }

        [MaxLength(255)]
        public string? Website { get; set; }

        public bool IsActive { get; set; } = true;

        // Навигационные свойства
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}