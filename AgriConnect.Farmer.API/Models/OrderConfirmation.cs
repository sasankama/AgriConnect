using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Farmer.API.Models
{
    public class OrderConfirmation
    {
        public int Id { get; set; }

        [Required]
        public string FarmerId { get; set; } = string.Empty;

        [Required]
        public string SupplierQuotationId { get; set; } = string.Empty;

        public DateTime ConfirmedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public string Status { get; set; } = "Confirmed";
    }
}