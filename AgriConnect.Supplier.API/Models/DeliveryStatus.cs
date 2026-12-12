using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Supplier.API.Models
{
    public class DeliveryStatus
    {
        public int Id { get; set; }

        [Required]
        public int SupplierQuotationId { get; set; }

        [Required]
        public string Status { get; set; } = "Pending";

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public string? Remarks { get; set; }
    }
}