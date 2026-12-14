using AgriConnect.Web.Services;
using AgriConnect.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgriConnect.Web.Controllers;

public class DashboardController : Controller
{
    private readonly FarmerApiReadClient _farmerApi;
    private readonly SupplierApiReadClient _supplierApi;
    private readonly OfficerApiReadClient _officerApi;
    private readonly AdminApiReadClient _adminApi;

    public DashboardController(
        FarmerApiReadClient farmerApi,
        SupplierApiReadClient supplierApi,
        OfficerApiReadClient officerApi,
        AdminApiReadClient adminApi)
    {
        _farmerApi = farmerApi;
        _supplierApi = supplierApi;
        _officerApi = officerApi;
        _adminApi = adminApi;
    }

    private static readonly IReadOnlyList<DashboardNavigationItemViewModel> FarmerNavigation =
    [
        new() { Action = nameof(Farmer), Title = "Overview", Description = "Your farmer workspace at a glance." },
        new() { Action = nameof(CropListings), Title = "Crop listings", Description = "View crop listings currently available in the system." },
        new() { Action = nameof(AddCropListing), Title = "Add crop listing", Description = "Create a crop listing using the available listing form." },
        new() { Action = nameof(AvailableProducts), Title = "Available products", Description = "Browse products listed by the agricultural community." },
        new() { Action = nameof(SupplyRequests), Title = "Supply requests", Description = "Review supply request information and statuses." },
        new() { Action = nameof(OrderConfirmations), Title = "Order confirmations", Description = "View order confirmation information where available." }
    ];

    private static readonly IReadOnlyList<DashboardNavigationItemViewModel> SupplierNavigation =
    [
        new() { Action = nameof(Supplier), Title = "Overview", Description = "Your supplier workspace at a glance." },
        new() { Action = nameof(Inventory), Title = "Inventory", Description = "View supplier inventory records." },
        new() { Action = nameof(AddInventory), Title = "Add inventory", Description = "Create a supplier inventory item." },
        new() { Action = nameof(FarmerCropListings), Title = "Farmer crop listings", Description = "Browse crop listings available in the system." },
        new() { Action = nameof(Quotations), Title = "Quotations", Description = "View supplier quotation records." },
        new() { Action = nameof(DeliveryStatuses), Title = "Delivery status", Description = "View delivery status records." }
    ];

    private static readonly IReadOnlyList<DashboardNavigationItemViewModel> OfficerNavigation =
    [
        new() { Action = nameof(Officer), Title = "Overview", Description = "Your officer workspace at a glance." },
        new() { Action = nameof(Verifications), Title = "Verifications", Description = "Review officer verification records and statuses." },
        new() { Action = nameof(FarmerRequests), Title = "Farmer requests", Description = "Monitor farmer supply request information." },
        new() { Action = nameof(OfficerQuotations), Title = "Supplier quotations", Description = "Review quotations returned directly by the Supplier API." },
        new() { Action = nameof(OfficerChangeRequests), Title = "Admin change requests", Description = "View information about administrator decision changes." }
    ];

    private static readonly IReadOnlyList<DashboardNavigationItemViewModel> AdminNavigation =
    [
        new() { Action = nameof(Admin), Title = "Overview", Description = "Your administrator workspace at a glance." },
        new() { Action = nameof(DecisionChangeRequests), Title = "Decision change requests", Description = "View submitted decision change requests." },
        new() { Action = nameof(PendingDecisionChangeRequests), Title = "Pending review", Description = "Review requests awaiting administrator action." }
    ];

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> Farmer(CancellationToken cancellationToken)
    {
        var model = CreateWorkspace("Farmer", nameof(Farmer), FarmerNavigation, "A dedicated workspace for crop listings, supply requests and order activity.");
        var cropTask = _farmerApi.GetCropListingsAsync(cancellationToken);
        var requestsTask = _farmerApi.GetSupplyRequestsAsync(cancellationToken);
        var ordersTask = _farmerApi.GetOrderConfirmationsAsync(cancellationToken);
        var inventoryTask = _supplierApi.GetInventoryAsync(cancellationToken);
        await Task.WhenAll(cropTask, requestsTask, ordersTask, inventoryTask);
        var cropSection = ToSection(await cropTask);
        var requestSection = ToSection(await requestsTask);
        var orderSection = ToSection(await ordersTask);
        var inventorySection = ToSection(await inventoryTask);
        return View("Workspace", model with
        {
            CropListings = cropSection,
            SupplyRequests = requestSection,
            OrderConfirmations = orderSection,
            SupplierInventory = inventorySection,
            Metrics =
            [
                ToMetric("Crop listings", cropSection),
                ToMetric("Supply requests", requestSection),
                ToMetric("Order confirmations", orderSection),
                ToMetric("Supplier inventory", inventorySection)
            ],
            DataNotice = "Counts reflect system-wide API records. The APIs do not link these records to the signed-in Identity user, so they are not presented as personal account totals."
        });
    }

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> CropListings(CancellationToken cancellationToken)
    {
        var result = await _farmerApi.GetCropListingsAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Farmer", nameof(CropListings), FarmerNavigation, "Crop listings returned by the Farmer API.") with { CropListings = ToSection(result) });
    }

    [Authorize(Roles = "Farmer")]
    public IActionResult AddCropListing() => View("Workspace", CreateWorkspace("Farmer", nameof(AddCropListing), FarmerNavigation, "Create a crop listing using the available listing form."));

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> AvailableProducts(CancellationToken cancellationToken)
    {
        var result = await _supplierApi.GetInventoryAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Farmer", nameof(AvailableProducts), FarmerNavigation, "Supplier inventory records returned by the Supplier API.") with { SupplierInventory = ToSection(result) });
    }

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> SupplyRequests(CancellationToken cancellationToken)
    {
        var result = await _farmerApi.GetSupplyRequestsAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Farmer", nameof(SupplyRequests), FarmerNavigation, "Supply requests returned by the Farmer API.") with { SupplyRequests = ToSection(result) });
    }

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> OrderConfirmations(CancellationToken cancellationToken)
    {
        var result = await _farmerApi.GetOrderConfirmationsAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Farmer", nameof(OrderConfirmations), FarmerNavigation, "Order confirmations returned by the Farmer API.") with { OrderConfirmations = ToSection(result) });
    }

    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> Supplier(CancellationToken cancellationToken)
    {
        var model = CreateWorkspace("Supplier", nameof(Supplier), SupplierNavigation, "A supplier workspace for inventory, farmer listings, quotations and delivery updates.");
        var inventoryTask = _supplierApi.GetInventoryAsync(cancellationToken);
        var cropsTask = _farmerApi.GetCropListingsAsync(cancellationToken);
        var quotationsTask = _supplierApi.GetQuotationsAsync(cancellationToken);
        var deliveriesTask = _supplierApi.GetDeliveryStatusesAsync(cancellationToken);
        await Task.WhenAll(inventoryTask, cropsTask, quotationsTask, deliveriesTask);
        var inventory = ToSection(await inventoryTask);
        var crops = ToSection(await cropsTask);
        var quotations = ToSection(await quotationsTask);
        var deliveries = ToSection(await deliveriesTask);
        return View("Workspace", model with
        {
            SupplierInventory = inventory,
            CropListings = crops,
            SupplierQuotations = quotations,
            DeliveryStatuses = deliveries,
            Metrics =
            [
                ToMetric("Inventory items", inventory),
                ToMetric("Farmer crop listings", crops),
                ToMetric("Quotations", quotations),
                ToMetric("Delivery records", deliveries)
            ],
            DataNotice = "Counts reflect system-wide API records. The APIs do not link these records to the signed-in Identity user, so they are not personal account totals."
        });
    }

    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> Inventory(CancellationToken cancellationToken)
    {
        var result = await _supplierApi.GetInventoryAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Supplier", nameof(Inventory), SupplierNavigation, "System-wide supplier inventory returned by the Supplier API.") with { SupplierInventory = ToSection(result) });
    }

    [Authorize(Roles = "Supplier")]
    public IActionResult AddInventory() => View("Workspace", CreateWorkspace("Supplier", nameof(AddInventory), SupplierNavigation, "Create a supplier inventory item."));

    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> FarmerCropListings(CancellationToken cancellationToken)
    {
        var result = await _farmerApi.GetCropListingsAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Supplier", nameof(FarmerCropListings), SupplierNavigation, "System-wide crop listings returned by the Farmer API.") with { CropListings = ToSection(result) });
    }

    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> Quotations(CancellationToken cancellationToken)
    {
        var result = await _supplierApi.GetQuotationsAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Supplier", nameof(Quotations), SupplierNavigation, "System-wide quotations returned by the Supplier API.") with { SupplierQuotations = ToSection(result) });
    }

    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> DeliveryStatuses(CancellationToken cancellationToken)
    {
        var result = await _supplierApi.GetDeliveryStatusesAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Supplier", nameof(DeliveryStatuses), SupplierNavigation, "System-wide delivery records returned by the Supplier API.") with { DeliveryStatuses = ToSection(result) });
    }

    [Authorize(Roles = "Officer")]
    public async Task<IActionResult> Officer(CancellationToken cancellationToken)
    {
        var model = CreateWorkspace("Officer", nameof(Officer), OfficerNavigation, "An agricultural oversight workspace for verifications, requests and supplier quotations.");
        var verificationsTask = _officerApi.GetVerificationsAsync(cancellationToken);
        var requestsTask = _officerApi.GetFarmerRequestsAsync(cancellationToken);
        var quotationsTask = _supplierApi.GetQuotationsAsync(cancellationToken);
        await Task.WhenAll(verificationsTask, requestsTask, quotationsTask);
        var verifications = ToSection(await verificationsTask);
        var requests = ToSection(await requestsTask);
        var quotations = ToSection(await quotationsTask);
        return View("Workspace", model with
        {
            OfficerVerifications = verifications,
            OfficerFarmerRequests = requests,
            SupplierQuotations = quotations,
            Metrics =
            [
                ToMetric("Verifications", verifications),
                ToMetric("Farmer requests", requests),
                ToMetric("Supplier quotations", quotations),
                UnavailableMetric("Admin change requests", "No Officer API read endpoint is available.")
            ],
            DataNotice = "Officer information is returned by system-wide API endpoints. API role claims are not verified by those endpoints."
        });
    }

    [Authorize(Roles = "Officer")]
    public async Task<IActionResult> Verifications(CancellationToken cancellationToken)
    {
        var result = await _officerApi.GetVerificationsAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Officer", nameof(Verifications), OfficerNavigation, "Officer verification records returned by the Officer API.") with { OfficerVerifications = ToSection(result) });
    }

    [Authorize(Roles = "Officer")]
    public async Task<IActionResult> FarmerRequests(CancellationToken cancellationToken)
    {
        var result = await _officerApi.GetFarmerRequestsAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Officer", nameof(FarmerRequests), OfficerNavigation, "Farmer requests returned through the Officer API.") with { OfficerFarmerRequests = ToSection(result) });
    }

    [Authorize(Roles = "Officer")]
    public async Task<IActionResult> OfficerQuotations(CancellationToken cancellationToken)
    {
        var result = await _supplierApi.GetQuotationsAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Officer", nameof(OfficerQuotations), OfficerNavigation, "Supplier quotations returned directly by the Supplier API.") with { SupplierQuotations = ToSection(result) });
    }

    [Authorize(Roles = "Officer")]
    public IActionResult OfficerChangeRequests() => RenderWorkspace("Officer", nameof(OfficerChangeRequests), OfficerNavigation, "The Officer API has no read endpoint for administrator change requests.");

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Admin(CancellationToken cancellationToken)
    {
        var result = await _adminApi.GetDecisionChangeRequestsAsync(cancellationToken);
        var requests = ToSection(result);
        var pending = ToFilteredSection(result, requests.Items.Where(request => request.AdminStatus == "Pending").ToArray());
        return View("Workspace", CreateWorkspace("Admin", nameof(Admin), AdminNavigation, "An administrative workspace for decision change requests and review activity.") with
        {
            DecisionChangeRequests = requests,
            PendingDecisionChangeRequests = pending,
            Metrics = [ToMetric("Decision change requests", requests), ToMetric("Pending review", pending)],
            DataNotice = "Request records are returned from the Admin API. Pending count is derived only from records whose AdminStatus is Pending."
        });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DecisionChangeRequests(CancellationToken cancellationToken)
    {
        var result = await _adminApi.GetDecisionChangeRequestsAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Admin", nameof(DecisionChangeRequests), AdminNavigation, "Decision change requests returned by the Admin API.") with { DecisionChangeRequests = ToSection(result) });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> PendingDecisionChangeRequests(CancellationToken cancellationToken)
    {
        var result = await _adminApi.GetDecisionChangeRequestsAsync(cancellationToken);
        var all = ToSection(result);
        var pending = ToFilteredSection(result, all.Items.Where(request => request.AdminStatus == "Pending").ToArray());
        return View("Workspace", CreateWorkspace("Admin", nameof(PendingDecisionChangeRequests), AdminNavigation, "Requests currently marked Pending by the Admin API.") with { PendingDecisionChangeRequests = pending });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DecisionChangeRequestDetails(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        var result = await _adminApi.GetDecisionChangeRequestAsync(id, cancellationToken);
        return View("Workspace", CreateWorkspace("Admin", nameof(DecisionChangeRequestDetails), AdminNavigation, "Decision change request details returned by the Admin API.") with
        {
            DecisionChangeRequestDetail = ToItemSection(result),
            DataNotice = result.Message ?? string.Empty
        });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ReviewDecisionChangeRequest(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        var result = await _adminApi.GetDecisionChangeRequestAsync(id, cancellationToken);
        return View("Workspace", CreateWorkspace("Admin", nameof(ReviewDecisionChangeRequest), AdminNavigation, "Read-only decision change request review.") with
        {
            DecisionChangeRequestDetail = ToItemSection(result),
            DataNotice = result.Message ?? string.Empty
        });
    }

    private IActionResult RenderWorkspace(
        string roleName,
        string action,
        IReadOnlyList<DashboardNavigationItemViewModel> navigation,
        string overviewDescription)
    {
        return View("Workspace", CreateWorkspace(roleName, action, navigation, overviewDescription));
    }

    private DashboardViewModel CreateWorkspace(
        string roleName,
        string action,
        IReadOnlyList<DashboardNavigationItemViewModel> navigation,
        string overviewDescription)
    {
        var activeItem = navigation.First(item => item.Action == action);
        var isOverview = action == navigation[0].Action;
        return new DashboardViewModel
        {
            RoleName = roleName,
            PageTitle = isOverview ? $"{roleName} dashboard" : activeItem.Title,
            PageDescription = isOverview ? overviewDescription : activeItem.Description,
            CurrentAction = action,
            IsOverview = isOverview,
            DataNotice = "API data integration is not available for this section.",
            Navigation = navigation
        };
    }

    private static ApiDataSectionViewModel<T> ToSection<T>(ApiReadResult<IReadOnlyList<T>> result)
    {
        return new ApiDataSectionViewModel<T>
        {
            State = result.State,
            Items = result.Data ?? Array.Empty<T>(),
            Message = result.Message ?? string.Empty
        };
    }

    private static DashboardMetricViewModel ToMetric<T>(string title, ApiDataSectionViewModel<T> section)
    {
        return new DashboardMetricViewModel
        {
            Title = title,
            State = section.State,
            Count = section.RecordCount,
            Message = section.Message
        };
    }

    private static DashboardMetricViewModel UnavailableMetric(string title, string message)
    {
        return new DashboardMetricViewModel
        {
            Title = title,
            State = ApiReadState.Unavailable,
            Message = message
        };
    }

    private static ApiDataSectionViewModel<T> ToFilteredSection<T>(
        ApiReadResult<IReadOnlyList<T>> result,
        IReadOnlyList<T> items)
    {
        if (result.State is not (ApiReadState.Success or ApiReadState.Empty))
        {
            return ToSection(result);
        }

        return new ApiDataSectionViewModel<T>
        {
            State = items.Count == 0 ? ApiReadState.Empty : ApiReadState.Success,
            Items = items,
            Message = string.Empty
        };
    }

    private static ApiDataSectionViewModel<T> ToItemSection<T>(ApiReadResult<T> result)
    {
        return new ApiDataSectionViewModel<T>
        {
            State = result.State,
            Items = result.Data is null ? Array.Empty<T>() : [result.Data],
            Message = result.Message ?? string.Empty
        };
    }
}
