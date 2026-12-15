using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Officer.API.DTOs;

public sealed class InitialOfficerDecisionDto
{
    [Required]
    [RegularExpression("^(Approved|Rejected)$")]
    public string Status { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Remarks { get; set; }
}
