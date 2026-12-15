using System.ComponentModel.DataAnnotations;
using AgriConnect.Web.Services;

namespace AgriConnect.Web.ViewModels;

public sealed class SupplyRequestFormViewModel
{
    [Required, StringLength(150)]
    public string ItemName { get; set; } = string.Empty;

    [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal? Quantity { get; set; }

    [Required, StringLength(250)]
    public string DeliveryLocation { get; set; } = string.Empty;

    [Required]
    public DateTime? PreferredDate { get; set; }
}

public sealed class SupplierInventoryFormViewModel
{
    [Required, StringLength(100)]
    public string ProductName { get; set; } = string.Empty;

    [Required, Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal? AvailableQuantity { get; set; }

    [Required, Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal? UnitPrice { get; set; }
}

public sealed class SupplierQuotationFormViewModel
{
    [Required]
    [Range(1, int.MaxValue)]
    public int SupplyRequestId { get; set; }

    [Required]
    public string ProductName { get; set; } = string.Empty;

    [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal? Quantity { get; set; }

    [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal? UnitPrice { get; set; }

    public IReadOnlyList<SupplyRequestApiModel> AvailableSupplyRequests { get; set; } = [];
    public string SupplyRequestNotice { get; set; } = string.Empty;
}
