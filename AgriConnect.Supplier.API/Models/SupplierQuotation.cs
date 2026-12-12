using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Supplier.API.Models
{
    public class SupplierQuotation
    {
        public int Id { get; set; }

        [Required]
        public string SupplierId { get; set; } = string.Empty;

        [Required]
        public int SupplyRequestId { get; set; }

        [Required]
        public string ProductName { get; set; } = string.Empty;

        [Range(0.01, double.MaxValue)]
        public decimal Quantity { get; set; }

        [Range(0.01, double.MaxValue)]
        public decimal UnitPrice { get; set; }

        public decimal TotalPrice => Quantity * UnitPrice;

        public DateTime QuotationDate { get; set; } = DateTime.UtcNow;

        public string Status { get; set; } = "Pending";
    }
}