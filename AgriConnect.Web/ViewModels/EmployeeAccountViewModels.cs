using System.ComponentModel.DataAnnotations;

namespace AgriConnect.Web.ViewModels;

public sealed class EmployeeAccountsViewModel
{
    public string? Search { get; init; }
    public IReadOnlyList<EmployeeAccountListItemViewModel> Officers { get; init; } = [];
    public IReadOnlyList<EmployeeAccountListItemViewModel> Farmers { get; init; } = [];
    public IReadOnlyList<EmployeeAccountListItemViewModel> Suppliers { get; init; } = [];
}

public sealed class EmployeeAccountListItemViewModel
{
    public required string Id { get; init; }
    public required string FullName { get; init; }
    public required string Email { get; init; }
    public required string Role { get; init; }
    public required string Status { get; init; }
    public required string StatusAction { get; init; }
    public bool IsDisabled { get; init; }
    public bool IsTemporarilyLocked { get; init; }
}

public sealed class CreateEmployeeAccountViewModel
{
    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8)]
    public string? TemporaryPassword { get; set; }
}

public sealed class ChangeTemporaryPasswordViewModel
{
    [Required]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword))]
    public string ConfirmPassword { get; set; } = string.Empty;
}
