
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Admin.API.Models
{
    public class DecisionChangeRequest
    {
        public int Id { get; set; }

        [Required]
        public int OfficerVerificationId { get; set; }

        [Required]
        [StringLength(100)]
        public string OfficerId { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string RequestedStatus { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string AdminStatus { get; set; } = "Pending";

        [StringLength(100)]
        public string? ReviewedBy { get; set; }

        [StringLength(500)]
        public string? AdminRemarks { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ReviewedAt { get; set; }
    }
}
