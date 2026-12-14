
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Officer.API.Models
{
    public class OfficerDecisionHistory
    {
        public int Id { get; set; }

        [Required]
        public int OfficerVerificationId { get; set; }

        [Required]
        public string PreviousStatus { get; set; } = string.Empty;

        [Required]
        public string NewStatus { get; set; } = string.Empty;

        public int? PreviousSupplierQuotationId { get; set; }

        public int? NewSupplierQuotationId { get; set; }

        public string? PreviousRemarks { get; set; }

        public string? NewRemarks { get; set; }

        [Required]
        public string ChangedByAdminId { get; set; } = string.Empty;

        [Required]
        public string ChangeReason { get; set; } = string.Empty;

        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    }
}
