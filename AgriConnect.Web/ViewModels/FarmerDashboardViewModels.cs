using System.ComponentModel.DataAnnotations;
using AgriConnect.Web.Services;

namespace AgriConnect.Web.ViewModels;

public sealed class CropListingFormViewModel
{
    [Required, StringLength(100)]
    public string CropName { get; set; } = string.Empty;

    [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal? QuantityKg { get; set; }

    [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal? PricePerKg { get; set; }

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;
}

public sealed class ConfirmOrderFormViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Select an approved quotation.")]
    public int SupplierQuotationId { get; set; }

    public IReadOnlyList<FarmerQuotationDashboardItem> ApprovedQuotations { get; set; } = [];
}

public sealed record FarmerQuotationDashboardItem(
    SupplierQuotationApiModel Quotation,
    SupplyRequestApiModel Request,
    string DecisionStatus,
    string? DecisionRemarks);

public sealed record FarmerOrderDashboardItem(
    OrderConfirmationApiModel Order,
    SupplierQuotationApiModel? Quotation,
    SupplyRequestApiModel? SupplyRequest,
    DeliveryStatusApiModel? DeliveryStatus,
    bool DeliveryDataAvailable);
