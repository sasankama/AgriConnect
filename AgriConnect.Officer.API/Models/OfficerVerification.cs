
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Officer.API.Models
{
    public class OfficerVerification
    {
        public int Id { get; set; }

        [Required]
        public int SupplyRequestId { get; set; }

        public int? SupplierQuotationId { get; set; }

        [Required]
        public string OfficerId { get; set; } = string.Empty;

        [Required]
        public string Status { get; set; } = "Pending";

        [StringLength(500)]
        public string? Remarks { get; set; }

        public DateTime? VerifiedAt { get; set; }
    }
}
