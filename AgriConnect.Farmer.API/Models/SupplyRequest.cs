
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Farmer.API.Models
{
    public class SupplyRequest
    {
        public int Id { get; set; }

        [Required]
        public string FarmerId { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string ItemName { get; set; } = string.Empty;

        [Range(0.01, double.MaxValue)]
        public decimal Quantity { get; set; }

        [Required]
        [StringLength(250)]
        public string DeliveryLocation { get; set; } = string.Empty;

        [Required]
        public DateTime PreferredDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
