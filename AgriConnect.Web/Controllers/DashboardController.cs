using System.Security.Claims;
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
        new() { Action = nameof(SupplyRequests), Title = "Submit Supply Request", Description = "Submit and review your supply requests." },
        new() { Action = nameof(AddCropListing), Title = "Add Crop Listing", Description = "Publish a crop listing." },
        new() { Action = nameof(CropListings), Title = "My Crop Listings", Description = "View your published crops." },
        new() { Action = nameof(AvailableProducts), Title = "Available Products", Description = "Browse supplier inventory records." },
        new() { Action = nameof(SupplierQuotations), Title = "Supplier Quotations", Description = "Review quotations for your supply requests." },
        new() { Action = nameof(CompareApprovedQuotations), Title = "Compare Approved Quotations", Description = "Compare offers approved by an Officer." },
        new() { Action = nameof(ConfirmOrder), Title = "Confirm Order", Description = "Confirm an approved supplier quotation." },
        new() { Action = nameof(OrderConfirmations), Title = "My Orders and Deliveries", Description = "Review your confirmed orders and available delivery updates." }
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
        new() { Action = nameof(PendingDecisionChangeRequests), Title = "Pending review", Description = "Review requests awaiting administrator action." },
        new() { Controller = "EmployeeAccounts", Action = "Index", Title = "Employee Management", Description = "Create and manage company-issued Officer and Admin accounts." }
    ];

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> Farmer(CancellationToken cancellationToken)
    {
        var farmerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(farmerId))
        {
            return Challenge();
        }

        var model = CreateWorkspace("Farmer", nameof(Farmer), FarmerNavigation, "A dedicated workspace for your crops, requests, quotations and orders.");
        var cropsTask = GetFarmerCropListingsAsync(farmerId, cancellationToken);
        var requestsTask = GetFarmerSupplyRequestsAsync(farmerId, cancellationToken);
        var quotationsTask = GetFarmerQuotationsAsync(farmerId, approvedOnly: true, cancellationToken);
        var ordersTask = GetFarmerOrdersAsync(farmerId, cancellationToken);
        await Task.WhenAll(cropsTask, requestsTask, quotationsTask, ordersTask);
        var crops = ToSection(await cropsTask);
        var requests = ToSection(await requestsTask);
        var quotations = ToSection(await quotationsTask);
        var orders = ToSection(await ordersTask);

        return View("Workspace", model with
        {
            CropListings = crops,
            SupplyRequests = requests,
            ApprovedFarmerQuotations = quotations,
            FarmerOrders = orders,
            Metrics =
            [
                ToMetric("My crop listings", crops),
                ToMetric("My supply requests", requests),
                ToMetric("Approved quotations", quotations),
                ToMetric("My orders", orders)
            ],
            DataNotice = "Farmer records are filtered by the signed-in Identity user ID. Delivery details are shown only when returned by the Supplier API."
        });
    }

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> CropListings(CancellationToken cancellationToken)
    {
        var farmerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(farmerId)) return Challenge();
        var result = await GetFarmerCropListingsAsync(farmerId, cancellationToken);
        return View("Workspace", CreateWorkspace("Farmer", nameof(CropListings), FarmerNavigation, "Your published crop listings.") with { CropListings = ToSection(result) });
    }

    [Authorize(Roles = "Farmer")]
    public IActionResult AddCropListing() => View("Workspace", CreateWorkspace("Farmer", nameof(AddCropListing), FarmerNavigation, "Publish a crop listing.") with { CropListingForm = new CropListingFormViewModel() });

    [Authorize(Roles = "Farmer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCropListing(CropListingFormViewModel form, CancellationToken cancellationToken)
    {
        var farmerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(farmerId)) return Challenge();
        if (!ModelState.IsValid)
        {
            return View("Workspace", CreateWorkspace("Farmer", nameof(AddCropListing), FarmerNavigation, "Publish a crop listing.") with { CropListingForm = form });
        }

        var result = await _farmerApi.CreateCropListingAsync(farmerId, form.CropName, form.QuantityKg!.Value, form.PricePerKg!.Value, form.Description, cancellationToken);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View("Workspace", CreateWorkspace("Farmer", nameof(AddCropListing), FarmerNavigation, "Publish a crop listing.") with { CropListingForm = form });
        }

        TempData["DashboardSuccess"] = "Your crop listing was published successfully.";
        return RedirectToAction(nameof(CropListings));
    }

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> AvailableProducts(CancellationToken cancellationToken)
    {
        var result = await _supplierApi.GetInventoryAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Farmer", nameof(AvailableProducts), FarmerNavigation, "Supplier inventory records returned by the Supplier API.") with { SupplierInventory = ToSection(result) });
    }

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> SupplyRequests(CancellationToken cancellationToken)
    {
        return await RenderSupplyRequestsAsync(new SupplyRequestFormViewModel(), cancellationToken);
    }

    [Authorize(Roles = "Farmer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSupplyRequest(SupplyRequestFormViewModel form, CancellationToken cancellationToken)
    {
        var farmerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(farmerId))
        {
            ModelState.AddModelError(string.Empty, "Your account could not be identified. Please sign in again.");
            return await RenderSupplyRequestsAsync(form, cancellationToken);
        }

        if (!ModelState.IsValid)
        {
            return await RenderSupplyRequestsAsync(form, cancellationToken);
        }

        var result = await _farmerApi.CreateSupplyRequestAsync(
            farmerId,
            form.ItemName,
            form.Quantity!.Value,
            form.DeliveryLocation,
            form.PreferredDate!.Value,
            cancellationToken);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return await RenderSupplyRequestsAsync(form, cancellationToken);
        }

        TempData["DashboardSuccess"] = "Your supply request was submitted successfully.";
        return RedirectToAction(nameof(SupplyRequests));
    }

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> SupplierQuotations(CancellationToken cancellationToken)
    {
        var farmerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(farmerId)) return Challenge();
        var result = await GetFarmerQuotationsAsync(farmerId, approvedOnly: false, cancellationToken);
        return View("Workspace", CreateWorkspace("Farmer", nameof(SupplierQuotations), FarmerNavigation, "Quotations for your supply requests.") with { FarmerQuotations = ToSection(result) });
    }

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> CompareApprovedQuotations(CancellationToken cancellationToken)
    {
        var farmerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(farmerId)) return Challenge();
        var result = await GetFarmerQuotationsAsync(farmerId, approvedOnly: true, cancellationToken);
        var section = ToSection(result);
        if (section.State is ApiReadState.Success or ApiReadState.Empty)
        {
            section = ToFilteredSection(result, section.Items.OrderBy(item => item.Quotation.TotalPrice).ToArray());
        }
        return View("Workspace", CreateWorkspace("Farmer", nameof(CompareApprovedQuotations), FarmerNavigation, "Approved offers sorted by total price.") with { ApprovedFarmerQuotations = section });
    }

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> ConfirmOrder(CancellationToken cancellationToken)
    {
        var farmerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(farmerId)) return Challenge();
        return await RenderConfirmOrderAsync(farmerId, new ConfirmOrderFormViewModel(), cancellationToken);
    }

    [Authorize(Roles = "Farmer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOrderConfirmation(ConfirmOrderFormViewModel form, CancellationToken cancellationToken)
    {
        var farmerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(farmerId)) return Challenge();
        if (!ModelState.IsValid)
        {
            return await RenderConfirmOrderAsync(farmerId, form, cancellationToken);
        }

        var approved = await GetFarmerQuotationsAsync(farmerId, approvedOnly: true, cancellationToken);
        if (approved.State is not (ApiReadState.Success or ApiReadState.Empty) || approved.Data is null)
        {
            ModelState.AddModelError(string.Empty, approved.Message ?? "Approved quotations could not be verified.");
            return await RenderConfirmOrderAsync(farmerId, form, cancellationToken);
        }

        var selected = approved.Data.FirstOrDefault(item => item.Quotation.Id == form.SupplierQuotationId);
        if (selected is null)
        {
            ModelState.AddModelError(nameof(form.SupplierQuotationId), "Select an approved quotation for one of your supply requests.");
            return await RenderConfirmOrderAsync(farmerId, form, cancellationToken);
        }

        var existingOrders = await _farmerApi.GetOrderConfirmationsAsync(cancellationToken);
        if (existingOrders.State is not (ApiReadState.Success or ApiReadState.Empty))
        {
            ModelState.AddModelError(string.Empty, "Existing orders could not be checked. Please try again later.");
            return await RenderConfirmOrderAsync(farmerId, form, cancellationToken);
        }

        if (existingOrders.Data?.Any(order => order.FarmerId == farmerId && order.SupplierQuotationId == selected.Quotation.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)) == true)
        {
            ModelState.AddModelError(string.Empty, "You have already confirmed an order for this quotation.");
            return await RenderConfirmOrderAsync(farmerId, form, cancellationToken);
        }

        var result = await _farmerApi.CreateOrderConfirmationAsync(
            farmerId,
            selected.Quotation.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            cancellationToken);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return await RenderConfirmOrderAsync(farmerId, form, cancellationToken);
        }

        TempData["DashboardSuccess"] = "Your order was confirmed successfully.";
        return RedirectToAction(nameof(OrderConfirmations));
    }

    [Authorize(Roles = "Farmer")]
    public async Task<IActionResult> OrderConfirmations(CancellationToken cancellationToken)
    {
        var farmerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(farmerId)) return Challenge();
        var result = await GetFarmerOrdersAsync(farmerId, cancellationToken);
        return View("Workspace", CreateWorkspace("Farmer", nameof(OrderConfirmations), FarmerNavigation, "Your confirmed orders and available delivery updates.") with
        {
            FarmerOrders = ToSection(result),
            DataNotice = "Delivery details are supplied by the Supplier API and may be absent until a supplier records an update."
        });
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
    public Task<IActionResult> AddInventory(CancellationToken cancellationToken) =>
        RenderInventoryFormAsync(new SupplierInventoryFormViewModel(), cancellationToken);

    [Authorize(Roles = "Supplier")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateInventory(SupplierInventoryFormViewModel form, CancellationToken cancellationToken)
    {
        var supplierId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(supplierId))
        {
            ModelState.AddModelError(string.Empty, "Your account could not be identified. Please sign in again.");
            return await RenderInventoryFormAsync(form, cancellationToken);
        }

        if (!ModelState.IsValid)
        {
            return await RenderInventoryFormAsync(form, cancellationToken);
        }

        var result = await _supplierApi.CreateInventoryAsync(
            supplierId,
            form.ProductName,
            form.AvailableQuantity!.Value,
            form.UnitPrice!.Value,
            cancellationToken);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return await RenderInventoryFormAsync(form, cancellationToken);
        }

        TempData["DashboardSuccess"] = "Inventory was added successfully.";
        return RedirectToAction(nameof(Inventory));
    }

    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> FarmerCropListings(CancellationToken cancellationToken)
    {
        var result = await _farmerApi.GetCropListingsAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Supplier", nameof(FarmerCropListings), SupplierNavigation, "System-wide crop listings returned by the Farmer API.") with { CropListings = ToSection(result) });
    }

    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> Quotations(CancellationToken cancellationToken)
    {
        return await RenderQuotationsAsync(new SupplierQuotationFormViewModel(), cancellationToken);
    }

    [Authorize(Roles = "Supplier")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateQuotation(SupplierQuotationFormViewModel form, CancellationToken cancellationToken)
    {
        var supplierId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(supplierId))
        {
            ModelState.AddModelError(string.Empty, "Your account could not be identified. Please sign in again.");
            return await RenderQuotationsAsync(form, cancellationToken);
        }

        if (!ModelState.IsValid)
        {
            return await RenderQuotationsAsync(form, cancellationToken);
        }

        var requests = await _farmerApi.GetSupplyRequestsAsync(cancellationToken);
        if (requests.State is not (ApiReadState.Success or ApiReadState.Empty))
        {
            ModelState.AddModelError(string.Empty, "Farmer requests could not be verified right now. Please try again later.");
            return await RenderQuotationsAsync(form, cancellationToken);
        }

        if (requests.Data is null || !requests.Data.Any(request => request.Id == form.SupplyRequestId))
        {
            ModelState.AddModelError(nameof(form.SupplyRequestId), "Select an existing farmer supply request.");
            return await RenderQuotationsAsync(form, cancellationToken);
        }

        var result = await _supplierApi.CreateQuotationAsync(
            supplierId,
            form.SupplyRequestId,
            form.ProductName,
            form.Quantity!.Value,
            form.UnitPrice!.Value,
            cancellationToken);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return await RenderQuotationsAsync(form, cancellationToken);
        }

        TempData["DashboardSuccess"] = "Your quotation was submitted successfully.";
        return RedirectToAction(nameof(Quotations));
    }

    [Authorize(Roles = "Supplier")]
    public async Task<IActionResult> DeliveryStatuses(CancellationToken cancellationToken)
    {
        var result = await _supplierApi.GetDeliveryStatusesAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Supplier", nameof(DeliveryStatuses), SupplierNavigation, "System-wide delivery records returned by the Supplier API.") with { DeliveryStatuses = ToSection(result) });
    }

    [Authorize(Roles = "Officer,Admin")]
    public async Task<IActionResult> Workspace(CancellationToken cancellationToken)
    {
        if (User.IsInRole("Admin"))
        {
            return await AdminWorkspaceAsync(cancellationToken);
        }

        return await OfficerWorkspaceAsync(cancellationToken);
    }

    [Authorize(Roles = "Officer")]
    public Task<IActionResult> Officer(CancellationToken cancellationToken) =>
        OfficerWorkspaceAsync(cancellationToken);

    private async Task<IActionResult> OfficerWorkspaceAsync(CancellationToken cancellationToken)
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
    public Task<IActionResult> Admin(CancellationToken cancellationToken) =>
        AdminWorkspaceAsync(cancellationToken);

    private async Task<IActionResult> AdminWorkspaceAsync(CancellationToken cancellationToken)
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

    private async Task<IActionResult> RenderSupplyRequestsAsync(
        SupplyRequestFormViewModel form,
        CancellationToken cancellationToken)
    {
        var farmerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = string.IsNullOrWhiteSpace(farmerId)
            ? new ApiReadResult<IReadOnlyList<SupplyRequestApiModel>>(ApiReadState.Rejected, Message: "Your account could not be identified. Please sign in again.")
            : await GetFarmerSupplyRequestsAsync(farmerId, cancellationToken);
        return View("Workspace", CreateWorkspace("Farmer", nameof(SupplyRequests), FarmerNavigation, "Submit and review your supply requests.") with
        {
            SupplyRequests = ToSection(result),
            SupplyRequestForm = form
        });
    }

    private async Task<IActionResult> RenderConfirmOrderAsync(
        string farmerId,
        ConfirmOrderFormViewModel form,
        CancellationToken cancellationToken)
    {
        var result = await GetFarmerQuotationsAsync(farmerId, approvedOnly: true, cancellationToken);
        form.ApprovedQuotations = result.Data ?? Array.Empty<FarmerQuotationDashboardItem>();
        return View("Workspace", CreateWorkspace("Farmer", nameof(ConfirmOrder), FarmerNavigation, "Choose an Officer-approved quotation for one of your requests.") with
        {
            ApprovedFarmerQuotations = ToSection(result),
            ConfirmOrderForm = form,
            DataNotice = result.Message ?? string.Empty
        });
    }

    private async Task<ApiReadResult<IReadOnlyList<CropListingApiModel>>> GetFarmerCropListingsAsync(string farmerId, CancellationToken cancellationToken)
    {
        var result = await _farmerApi.GetCropListingsAsync(cancellationToken);
        if (result.State is not (ApiReadState.Success or ApiReadState.Empty)) return result;
        var ownListings = (result.Data ?? Array.Empty<CropListingApiModel>())
            .Where(item => string.Equals(item.FarmerId, farmerId, StringComparison.Ordinal))
            .ToArray();
        return new ApiReadResult<IReadOnlyList<CropListingApiModel>>(
            ownListings.Length == 0 ? ApiReadState.Empty : ApiReadState.Success,
            ownListings);
    }

    private async Task<ApiReadResult<IReadOnlyList<SupplyRequestApiModel>>> GetFarmerSupplyRequestsAsync(string farmerId, CancellationToken cancellationToken)
    {
        var result = await _farmerApi.GetSupplyRequestsAsync(cancellationToken);
        if (result.State is not (ApiReadState.Success or ApiReadState.Empty)) return result;
        var ownRequests = (result.Data ?? Array.Empty<SupplyRequestApiModel>())
            .Where(item => string.Equals(item.FarmerId, farmerId, StringComparison.Ordinal))
            .ToArray();
        return new ApiReadResult<IReadOnlyList<SupplyRequestApiModel>>(
            ownRequests.Length == 0 ? ApiReadState.Empty : ApiReadState.Success,
            ownRequests);
    }

    private async Task<ApiReadResult<IReadOnlyList<FarmerQuotationDashboardItem>>> GetFarmerQuotationsAsync(
        string farmerId,
        bool approvedOnly,
        CancellationToken cancellationToken)
    {
        var requestsTask = GetFarmerSupplyRequestsAsync(farmerId, cancellationToken);
        var quotationsTask = _supplierApi.GetQuotationsAsync(cancellationToken);
        var decisionsTask = _officerApi.GetVerificationsAsync(cancellationToken);
        await Task.WhenAll(requestsTask, quotationsTask, decisionsTask);
        var requests = await requestsTask;
        var quotations = await quotationsTask;
        var decisions = await decisionsTask;

        if (requests.State is not (ApiReadState.Success or ApiReadState.Empty))
            return new ApiReadResult<IReadOnlyList<FarmerQuotationDashboardItem>>(requests.State, Message: requests.Message);
        if (quotations.State is not (ApiReadState.Success or ApiReadState.Empty))
            return new ApiReadResult<IReadOnlyList<FarmerQuotationDashboardItem>>(quotations.State, Message: quotations.Message);
        if (decisions.State is not (ApiReadState.Success or ApiReadState.Empty))
            return new ApiReadResult<IReadOnlyList<FarmerQuotationDashboardItem>>(decisions.State, Message: decisions.Message);

        var ownRequests = requests.Data ?? Array.Empty<SupplyRequestApiModel>();
        var requestsById = ownRequests.ToDictionary(request => request.Id);
        var decisionItems = decisions.Data ?? Array.Empty<OfficerVerificationApiModel>();
        var items = (quotations.Data ?? Array.Empty<SupplierQuotationApiModel>())
            .Where(quotation => requestsById.ContainsKey(quotation.SupplyRequestId))
            .Select(quotation =>
            {
                var decision = decisionItems.FirstOrDefault(item =>
                    item.SupplierQuotationId == quotation.Id && item.SupplyRequestId == quotation.SupplyRequestId);
                return new FarmerQuotationDashboardItem(
                    quotation,
                    requestsById[quotation.SupplyRequestId],
                    decision?.Status ?? "Pending review",
                    decision?.Remarks);
            })
            .Where(item => !approvedOnly || string.Equals(item.DecisionStatus, "Approved", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return new ApiReadResult<IReadOnlyList<FarmerQuotationDashboardItem>>(
            items.Length == 0 ? ApiReadState.Empty : ApiReadState.Success,
            items);
    }

    private async Task<ApiReadResult<IReadOnlyList<FarmerOrderDashboardItem>>> GetFarmerOrdersAsync(string farmerId, CancellationToken cancellationToken)
    {
        var ordersTask = _farmerApi.GetOrderConfirmationsAsync(cancellationToken);
        var requestsTask = GetFarmerSupplyRequestsAsync(farmerId, cancellationToken);
        var quotationsTask = _supplierApi.GetQuotationsAsync(cancellationToken);
        var deliveriesTask = _supplierApi.GetDeliveryStatusesAsync(cancellationToken);
        await Task.WhenAll(ordersTask, requestsTask, quotationsTask, deliveriesTask);
        var orders = await ordersTask;
        if (orders.State is not (ApiReadState.Success or ApiReadState.Empty))
            return new ApiReadResult<IReadOnlyList<FarmerOrderDashboardItem>>(orders.State, Message: orders.Message);

        var requests = await requestsTask;
        var quotationsResult = await quotationsTask;
        var deliveriesResult = await deliveriesTask;
        var quotations = quotationsResult.Data ?? Array.Empty<SupplierQuotationApiModel>();
        var deliveries = deliveriesResult.Data ?? Array.Empty<DeliveryStatusApiModel>();
        var ownRequests = requests.Data ?? Array.Empty<SupplyRequestApiModel>();
        var ownOrders = (orders.Data ?? Array.Empty<OrderConfirmationApiModel>())
            .Where(order => string.Equals(order.FarmerId, farmerId, StringComparison.Ordinal))
            .Select(order =>
            {
                var quotation = quotations.FirstOrDefault(item =>
                    ownRequests.Any(request => request.Id == item.SupplyRequestId) &&
                    string.Equals(item.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), order.SupplierQuotationId, StringComparison.Ordinal));
                var request = quotation is null
                    ? null
                    : ownRequests.FirstOrDefault(item => item.Id == quotation.SupplyRequestId);
                var delivery = quotation is null
                    ? null
                    : deliveries.Where(item => item.SupplierQuotationId == quotation.Id).OrderByDescending(item => item.UpdatedAt).FirstOrDefault();
                var deliveryAvailable = deliveriesResult.State is ApiReadState.Success or ApiReadState.Empty;
                return new FarmerOrderDashboardItem(order, quotation, request, delivery, deliveryAvailable);
            })
            .ToArray();
        return new ApiReadResult<IReadOnlyList<FarmerOrderDashboardItem>>(
            ownOrders.Length == 0 ? ApiReadState.Empty : ApiReadState.Success,
            ownOrders);
    }

    private async Task<IActionResult> RenderInventoryFormAsync(
        SupplierInventoryFormViewModel form,
        CancellationToken cancellationToken)
    {
        var result = await _supplierApi.GetInventoryAsync(cancellationToken);
        return View("Workspace", CreateWorkspace("Supplier", nameof(AddInventory), SupplierNavigation, "Create a supplier inventory item.") with
        {
            SupplierInventory = ToSection(result),
            SupplierInventoryForm = form
        });
    }

    private async Task<IActionResult> RenderQuotationsAsync(
        SupplierQuotationFormViewModel form,
        CancellationToken cancellationToken)
    {
        var quotationsTask = _supplierApi.GetQuotationsAsync(cancellationToken);
        var requestsTask = _farmerApi.GetSupplyRequestsAsync(cancellationToken);
        await Task.WhenAll(quotationsTask, requestsTask);
        var requests = await requestsTask;
        form.AvailableSupplyRequests = requests.Data ?? Array.Empty<SupplyRequestApiModel>();
        form.SupplyRequestNotice = requests.State == ApiReadState.Empty
            ? "No farmer supply requests are currently available for quotations."
            : requests.Message ?? string.Empty;
        return View("Workspace", CreateWorkspace("Supplier", nameof(Quotations), SupplierNavigation, "System-wide quotations returned by the Supplier API.") with
        {
            SupplierQuotations = ToSection(await quotationsTask),
            SupplierQuotationForm = form,
            DataNotice = requests.Message ?? string.Empty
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
