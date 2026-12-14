
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Officer.API.DTOs
{
    public class OfficerDecisionDto
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int SupplyRequestId { get; set; }

        public int? SupplierQuotationId { get; set; }

        [Required]
        [StringLength(100)]
        public string OfficerId { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(Approved|Rejected)$",
            ErrorMessage = "Decision must be Approved or Rejected.")]
        public string Status { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Remarks { get; set; }
    }
}
