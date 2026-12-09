
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Farmer.API.Models
{
    public class CropListing
    {
        public int Id { get; set; }

        [Required]
        public string FarmerId { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string CropName { get; set; } = string.Empty;

        [Range(0.01, double.MaxValue)]
        public decimal QuantityKg { get; set; }

        [Range(0.01, double.MaxValue)]
        public decimal PricePerKg { get; set; }

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        public DateTime PostedDate { get; set; } = DateTime.UtcNow;
    }
}
