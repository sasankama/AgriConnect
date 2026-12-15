using AgriConnect.Web.Services;

namespace AgriConnect.Web.ViewModels;

public sealed record EmployeeDashboardViewModel
{
    public required string RoleName { get; init; }
    public required string PageTitle { get; init; }
    public required string PageDescription { get; init; }
    public required string CurrentSection { get; init; }
    public IReadOnlyList<EmployeeDashboardNavigationItem> Navigation { get; init; } = [];
    public IReadOnlyList<DashboardMetricViewModel> Metrics { get; init; } = [];
    public ApiDataSectionViewModel<OfficerVerificationApiModel> OfficerVerifications { get; init; } = new();
    public ApiDataSectionViewModel<OfficerFarmerRequestApiModel> OfficerFarmerRequests { get; init; } = new();
    public ApiDataSectionViewModel<SupplierQuotationApiModel> SupplierQuotations { get; init; } = new();
    public ApiDataSectionViewModel<DecisionChangeRequestApiModel> DecisionChangeRequests { get; init; } = new();
    public ApiDataSectionViewModel<OfficerDecisionHistoryApiModel> OfficerDecisionHistory { get; init; } = new();
    public IReadOnlyList<AdminAccountRoleSummary> AccountOverview { get; init; } = [];
    public ApiDataSectionViewModel<SupplyRequestApiModel> AdminSupplyRequests { get; init; } = new();
    public ApiDataSectionViewModel<AdminQuotationMonitoringItem> AdminSupplierQuotations { get; init; } = new();
    public ApiDataSectionViewModel<AdminOrderMonitoringItem> AdminOrders { get; init; } = new();
    public ApiDataSectionViewModel<AdminOfficerActivityItem> AdminOfficerActivity { get; init; } = new();
    public string QuotationRequestDataNotice { get; init; } = string.Empty;
    public string QuotationDecisionDataNotice { get; init; } = string.Empty;
    public string OrderQuotationDataNotice { get; init; } = string.Empty;
    public string OrderDeliveryDataNotice { get; init; } = string.Empty;
    public string OfficerRequestDataNotice { get; init; } = string.Empty;
    public string OfficerQuotationDataNotice { get; init; } = string.Empty;
    public ApiDataSectionViewModel<OfficerFarmerRequestApiModel> PendingFarmerRequests { get; init; } = new();
    public ApiDataSectionViewModel<OfficerVerificationApiModel> ApprovedFarmerDecisions { get; init; } = new();
    public ApiDataSectionViewModel<OfficerVerificationApiModel> RejectedFarmerDecisions { get; init; } = new();
    public ApiDataSectionViewModel<SupplierQuotationApiModel> PendingSupplierQuotations { get; init; } = new();
    public ApiDataSectionViewModel<OfficerVerificationApiModel> ApprovedSupplierDecisions { get; init; } = new();
    public ApiDataSectionViewModel<OfficerVerificationApiModel> RejectedSupplierDecisions { get; init; } = new();
}

public sealed class OfficerDecisionViewModel
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.RegularExpression("^(Approved|Rejected)$")]
    public string Status { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.StringLength(500)]
    public string? Remarks { get; set; }
}

public sealed class AdminDecisionChangeReviewViewModel
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.RegularExpression("^(Approved|Rejected)$")]
    public string Status { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.StringLength(500)]
    public string? Remarks { get; set; }
}

public sealed record AdminAccountRoleSummary(
    string Role,
    int Total,
    int Active,
    int Inactive,
    int TemporarilyLocked);

public sealed record AdminQuotationMonitoringItem(
    SupplierQuotationApiModel Quotation,
    SupplyRequestApiModel? RelatedRequest,
    OfficerVerificationApiModel? OfficerDecision);

public sealed record AdminOrderMonitoringItem(
    OrderConfirmationApiModel Order,
    SupplierQuotationApiModel? RelatedQuotation,
    SupplyRequestApiModel? RelatedRequest,
    DeliveryStatusApiModel? LatestDelivery);

public sealed record AdminOfficerActivityItem(
    OfficerVerificationApiModel Verification,
    SupplyRequestApiModel? RelatedRequest,
    SupplierQuotationApiModel? RelatedQuotation);

public sealed record EmployeeDashboardNavigationItem
{
    public required string Title { get; init; }
    public required string Section { get; init; }
    public string? Controller { get; init; }
    public string? Action { get; init; }
    public string? Description { get; init; }
}
