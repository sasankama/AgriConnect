using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Supplier.API.Models
{
    public class SupplierInventory
    {
        public int Id { get; set; }

        [Required]
        public string SupplierId { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string ProductName { get; set; } = string.Empty;

        [Range(0, double.MaxValue)]
        public decimal AvailableQuantity { get; set; }

        [Range(0, double.MaxValue)]
        public decimal UnitPrice { get; set; }

        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    }
}