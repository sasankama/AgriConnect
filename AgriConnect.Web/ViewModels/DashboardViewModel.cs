using AgriConnect.Web.Services;

namespace AgriConnect.Web.ViewModels;

public sealed record DashboardViewModel
{
    public string RoleName { get; init; } = string.Empty;
    public string PageTitle { get; init; } = string.Empty;
    public string PageDescription { get; init; } = string.Empty;
    public string CurrentAction { get; init; } = string.Empty;
    public bool IsOverview { get; init; }
    public string DataNotice { get; init; } = string.Empty;
    public string SearchQuery { get; init; } = string.Empty;
    public ApiDataSectionViewModel<CropListingApiModel> CropListings { get; init; } = new();
    public ApiDataSectionViewModel<SupplyRequestApiModel> SupplyRequests { get; init; } = new();
    public ApiDataSectionViewModel<OrderConfirmationApiModel> OrderConfirmations { get; init; } = new();
    public ApiDataSectionViewModel<SupplierInventoryApiModel> SupplierInventory { get; init; } = new();
    public ApiDataSectionViewModel<SupplierQuotationApiModel> SupplierQuotations { get; init; } = new();
    public ApiDataSectionViewModel<DeliveryStatusApiModel> DeliveryStatuses { get; init; } = new();
    public ApiDataSectionViewModel<OfficerVerificationApiModel> OfficerVerifications { get; init; } = new();
    public ApiDataSectionViewModel<OfficerFarmerRequestApiModel> OfficerFarmerRequests { get; init; } = new();
    public ApiDataSectionViewModel<DecisionChangeRequestApiModel> DecisionChangeRequests { get; init; } = new();
    public ApiDataSectionViewModel<DecisionChangeRequestApiModel> PendingDecisionChangeRequests { get; init; } = new();
    public ApiDataSectionViewModel<DecisionChangeRequestApiModel> DecisionChangeRequestDetail { get; init; } = new();
    public IReadOnlyList<DashboardMetricViewModel> Metrics { get; init; } = [];
    public IReadOnlyList<DashboardNavigationItemViewModel> Navigation { get; init; } = [];
}

public sealed class ApiDataSectionViewModel<T>
{
    public ApiReadState State { get; init; } = ApiReadState.Unavailable;
    public IReadOnlyList<T> Items { get; init; } = [];
    public string Message { get; init; } = "This data section is not connected.";

    public int? RecordCount => State is ApiReadState.Success or ApiReadState.Empty ? Items.Count : null;
}

public sealed class DashboardMetricViewModel
{
    public string Title { get; init; } = string.Empty;
    public ApiReadState State { get; init; }
    public int? Count { get; init; }
    public string Message { get; init; } = string.Empty;
}

public sealed class DashboardNavigationItemViewModel
{
    public string Action { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}
