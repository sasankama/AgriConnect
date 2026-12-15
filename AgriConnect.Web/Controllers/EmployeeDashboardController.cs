using AgriConnect.Web.Services;
using AgriConnect.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using AgriConnect.Web.Models;

namespace AgriConnect.Web.Controllers;

[Authorize(Roles = "Officer,Admin")]
public sealed class EmployeeDashboardController(
    OfficerApiReadClient officerApi,
    FarmerApiReadClient farmerApi,
    SupplierApiReadClient supplierApi,
    AdminApiReadClient adminApi,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    [Route("EmployeeDashboard")]
    [Authorize(Roles = "Officer,Admin")]
    public IActionResult Index()
    {
        if (User.IsInRole("Admin"))
        {
            return RedirectToAction(nameof(Admin));
        }

        if (User.IsInRole("Officer"))
        {
            return RedirectToAction(nameof(Officer));
        }

        return Challenge();
    }

    [HttpGet]
    [Route("EmployeeDashboard/Admin")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Admin(CancellationToken cancellationToken)
    {
        var decisionRequestsTask = adminApi.GetDecisionChangeRequestsAsync(cancellationToken);
        var supplyRequestsTask = farmerApi.GetSupplyRequestsAsync(cancellationToken);
        var quotationsTask = supplierApi.GetQuotationsAsync(cancellationToken);
        var ordersTask = farmerApi.GetOrderConfirmationsAsync(cancellationToken);
        var deliveriesTask = supplierApi.GetDeliveryStatusesAsync(cancellationToken);
        var verificationsTask = officerApi.GetVerificationsAsync(cancellationToken);
        var decisionHistoryTask = officerApi.GetDecisionHistoryAsync(cancellationToken);
        await Task.WhenAll(decisionRequestsTask, supplyRequestsTask, quotationsTask, ordersTask, deliveriesTask, verificationsTask, decisionHistoryTask);

        var decisionRequestResult = await decisionRequestsTask;
        var supplyRequestResult = await supplyRequestsTask;
        var quotationResult = await quotationsTask;
        var orderResult = await ordersTask;
        var deliveryResult = await deliveriesTask;
        var verificationResult = await verificationsTask;
        var decisionHistoryResult = await decisionHistoryTask;

        var requests = ToSection(decisionRequestResult);
        var pending = ToFilteredSection(decisionRequestResult,
            requests.Items.Where(request => request.AdminStatus == "Pending").ToArray());
        var supplyRequests = ToSection(supplyRequestResult);
        var quotations = ToSection(quotationResult);
        var orders = ToSection(orderResult);
        var deliveries = ToSection(deliveryResult);
        var verifications = ToSection(verificationResult);

        var requestById = supplyRequests.Items.ToDictionary(request => request.Id);
        var quotationById = quotations.Items.ToDictionary(quotation => quotation.Id);
        var verificationByQuotationId = verifications.Items
            .Where(verification => verification.SupplierQuotationId.HasValue)
            .GroupBy(verification => verification.SupplierQuotationId!.Value)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.VerifiedAt).First());
        var deliveryByQuotationId = deliveries.Items
            .GroupBy(delivery => delivery.SupplierQuotationId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.UpdatedAt).First());

        var adminQuotations = quotations.Items.Select(quotation => new AdminQuotationMonitoringItem(
            quotation,
            requestById.GetValueOrDefault(quotation.SupplyRequestId),
            verificationByQuotationId.GetValueOrDefault(quotation.Id))).ToArray();
        var adminOrders = orders.Items.Select(order =>
        {
            var hasQuotationId = int.TryParse(order.SupplierQuotationId, out var quotationId);
            var relatedQuotation = hasQuotationId ? quotationById.GetValueOrDefault(quotationId) : null;
            return new AdminOrderMonitoringItem(
                order,
                relatedQuotation,
                relatedQuotation is null ? null : requestById.GetValueOrDefault(relatedQuotation.SupplyRequestId),
                hasQuotationId ? deliveryByQuotationId.GetValueOrDefault(quotationId) : null);
        }).ToArray();
        var adminVerifications = verifications.Items.Select(verification => new AdminOfficerActivityItem(
            verification,
            requestById.GetValueOrDefault(verification.SupplyRequestId),
            verification.SupplierQuotationId.HasValue
                ? quotationById.GetValueOrDefault(verification.SupplierQuotationId.Value)
                : null)).ToArray();

        var now = DateTimeOffset.UtcNow;
        var accountOverview = new[]
        {
            await GetAccountSummaryAsync("Farmer", now),
            await GetAccountSummaryAsync("Supplier", now),
            await GetAccountSummaryAsync("Officer", now)
        };

        return View("Index", new EmployeeDashboardViewModel
        {
            RoleName = "Admin",
            PageTitle = "Admin employee dashboard",
            PageDescription = "Platform account, transaction and agricultural activity monitoring.",
            CurrentSection = "Overview",
            Navigation =
            [
                new() { Title = "Overview", Section = "Overview", Description = "Administrative workspace overview." },
                new() { Title = "Account Overview", Section = "AccountOverview", Description = "Farmer, Supplier and Officer account totals." },
                new() { Title = "Supply Requests", Section = "AdminSupplyRequests", Description = "Monitor farmer supply requests." },
                new() { Title = "Supplier Quotations", Section = "AdminSupplierQuotations", Description = "Monitor supplier offers and officer decisions." },
                new() { Title = "Orders and Deliveries", Section = "AdminOrders", Description = "Monitor confirmed orders and available delivery updates." },
                new() { Title = "Officer Activity", Section = "AdminOfficerActivity", Description = "Review Officer verification records." },
                new() { Title = "Decision History", Section = "AdminDecisionHistory", Description = "Review Admin changes to Officer decisions." },
                new() { Title = "Employee Management", Section = "EmployeeManagement", Controller = "EmployeeAccounts", Action = "Index", Description = "Manage Farmer, Supplier and Officer accounts." },
                new() { Title = "Decision Change Requests", Section = "DecisionChangeRequests", Description = "Review submitted decision change requests." }
            ],
            Metrics =
            [
                ToMetric("Farmer accounts", accountOverview[0].Total),
                ToMetric("Supplier accounts", accountOverview[1].Total),
                ToMetric("Officer accounts", accountOverview[2].Total),
                ToMetric("Supply requests", supplyRequests),
                ToMetric("Supplier quotations", quotations),
                ToMetric("Confirmed orders", orders),
                ToMetric("Officer verifications", verifications),
                ToMetric("Pending change reviews", pending)
            ],
            DecisionChangeRequests = requests,
            OfficerDecisionHistory = ToSection(decisionHistoryResult),
            AccountOverview = accountOverview,
            AdminSupplyRequests = supplyRequests,
            AdminSupplierQuotations = MapSection(quotations, adminQuotations),
            AdminOrders = MapSection(orders, adminOrders),
            AdminOfficerActivity = MapSection(verifications, adminVerifications),
            QuotationRequestDataNotice = GetUnavailableNotice(supplyRequests, "Farmer supply request details are unavailable."),
            QuotationDecisionDataNotice = GetUnavailableNotice(verifications, "Officer decision records are unavailable."),
            OrderQuotationDataNotice = GetUnavailableNotice(quotations, "Supplier quotation details are unavailable."),
            OrderDeliveryDataNotice = GetUnavailableNotice(deliveries, "Delivery status data is unavailable."),
            OfficerRequestDataNotice = GetUnavailableNotice(supplyRequests, "Farmer supply request details are unavailable."),
            OfficerQuotationDataNotice = GetUnavailableNotice(quotations, "Supplier quotation details are unavailable.")
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    [Route("EmployeeDashboard/Admin/decision-change-request/{id:int}/review")]
    public async Task<IActionResult> ReviewDecisionChangeRequest(
        int id,
        AdminDecisionChangeReviewViewModel model,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            TempData["AdminReviewError"] = "Choose Approve or Reject and enter remarks no longer than 500 characters.";
            return RedirectToAction(nameof(Admin));
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null || !await userManager.IsInRoleAsync(user, "Admin"))
        {
            return Forbid();
        }

        var existingRequest = await adminApi.GetDecisionChangeRequestAsync(id, cancellationToken);
        if (existingRequest.State != ApiReadState.Success || existingRequest.Data is null)
        {
            TempData["AdminReviewError"] = existingRequest.Message ?? "The decision change request could not be loaded.";
            return RedirectToAction(nameof(Admin));
        }

        if (!string.Equals(existingRequest.Data.AdminStatus, "Pending", StringComparison.Ordinal))
        {
            TempData["AdminReviewError"] = "This decision change request has already been reviewed.";
            return RedirectToAction(nameof(Admin));
        }

        var result = await adminApi.ReviewDecisionChangeRequestAsync(
            id,
            user.Id,
            model.Status,
            model.Remarks,
            cancellationToken);
        if (result.Success)
        {
            TempData["AdminReviewMessage"] = result.Message;
        }
        else
        {
            TempData["AdminReviewError"] = result.Message;
        }

        return RedirectToAction(nameof(Admin));
    }

    [HttpGet]
    [Route("EmployeeDashboard/Officer")]
    [Authorize(Roles = "Officer")]
    public async Task<IActionResult> Officer(CancellationToken cancellationToken)
    {
        var verificationsTask = officerApi.GetVerificationsAsync(cancellationToken);
        var requestsTask = officerApi.GetFarmerRequestsAsync(cancellationToken);
        var quotationsTask = supplierApi.GetQuotationsAsync(cancellationToken);
        await Task.WhenAll(verificationsTask, requestsTask, quotationsTask);

        var verifications = ToSection(await verificationsTask);
        var farmerRequests = ToSection(await requestsTask);
        var quotations = ToSection(await quotationsTask);

        var farmerDecisions = verifications.Items
            .Where(verification => verification.SupplierQuotationId == null)
            .ToArray();
        var quotationDecisions = verifications.Items
            .Where(verification => verification.SupplierQuotationId != null)
            .ToArray();

        var farmerDecidedIds = farmerDecisions
            .Select(verification => verification.SupplyRequestId)
            .ToHashSet();
        var quotationDecidedIds = quotationDecisions
            .Select(verification => verification.SupplierQuotationId!.Value)
            .ToHashSet();

        var pendingFarmerRequests = farmerRequests.State is ApiReadState.Success or ApiReadState.Empty
            ? farmerRequests.Items.Where(request => !farmerDecidedIds.Contains(request.Id)).ToArray()
            : Array.Empty<OfficerFarmerRequestApiModel>();
        var pendingSupplierQuotations = quotations.State is ApiReadState.Success or ApiReadState.Empty
            ? quotations.Items.Where(quotation => !quotationDecidedIds.Contains(quotation.Id)).ToArray()
            : Array.Empty<SupplierQuotationApiModel>();

        var approvedFarmer = farmerDecisions.Where(decision => decision.Status == "Approved").ToArray();
        var rejectedFarmer = farmerDecisions.Where(decision => decision.Status == "Rejected").ToArray();
        var approvedQuotations = quotationDecisions.Where(decision => decision.Status == "Approved").ToArray();
        var rejectedQuotations = quotationDecisions.Where(decision => decision.Status == "Rejected").ToArray();

        return View("Index", new EmployeeDashboardViewModel
        {
            RoleName = "Officer",
            PageTitle = "Officer employee dashboard",
            PageDescription = "Agricultural oversight for verifications, farmer requests and supplier quotations.",
            CurrentSection = "Overview",
            Navigation =
            [
                new() { Title = "Overview", Section = "Overview", Description = "Officer workspace overview." },
                new() { Title = "Verifications", Section = "Verifications", Description = "Review Officer verification records." },
                new() { Title = "Farmer Requests", Section = "FarmerRequests", Description = "Monitor farmer request records." },
                new() { Title = "Supplier Quotations", Section = "SupplierQuotations", Description = "Review supplier quotation records." }
            ],
            Metrics =
            [
                ToMetric("Verifications", verifications),
                ToMetric("Farmer requests", farmerRequests),
                ToMetric("Supplier quotations", quotations)
            ],
            OfficerVerifications = verifications,
            OfficerFarmerRequests = farmerRequests,
            SupplierQuotations = quotations,
            PendingFarmerRequests = ToFilteredSection(pendingFarmerRequests, farmerRequests),
            ApprovedFarmerDecisions = ToFilteredSection(approvedFarmer),
            RejectedFarmerDecisions = ToFilteredSection(rejectedFarmer),
            PendingSupplierQuotations = ToFilteredSection(pendingSupplierQuotations, quotations),
            ApprovedSupplierDecisions = ToFilteredSection(approvedQuotations),
            RejectedSupplierDecisions = ToFilteredSection(rejectedQuotations)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Officer")]
    [Route("EmployeeDashboard/Officer/supply-request/{id:int}/decision")]
    public async Task<IActionResult> DecideSupplyRequest(
        int id,
        OfficerDecisionViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["OfficerDecisionError"] = "Enter a valid Approved or Rejected status and remarks up to 500 characters.";
            return RedirectToAction(nameof(Officer));
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null || !await userManager.IsInRoleAsync(user, "Officer"))
        {
            return Forbid();
        }

        var result = await officerApi.DecideSupplyRequestAsync(id, user.Id, model.Status, model.Remarks, cancellationToken);
        if (result.Success)
        {
            TempData["OfficerDecisionMessage"] = "The farmer supply request decision was saved.";
        }
        else
        {
            TempData["OfficerDecisionError"] = result.Message;
        }

        return RedirectToAction(nameof(Officer));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Officer")]
    [Route("EmployeeDashboard/Officer/supplier-quotation/{id:int}/decision")]
    public async Task<IActionResult> DecideSupplierQuotation(
        int id,
        OfficerDecisionViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["OfficerDecisionError"] = "Enter a valid Approved or Rejected status and remarks up to 500 characters.";
            return RedirectToAction(nameof(Officer));
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null || !await userManager.IsInRoleAsync(user, "Officer"))
        {
            return Forbid();
        }

        var result = await officerApi.DecideSupplierQuotationAsync(id, user.Id, model.Status, model.Remarks, cancellationToken);
        if (result.Success)
        {
            TempData["OfficerDecisionMessage"] = "The supplier quotation decision was saved.";
        }
        else
        {
            TempData["OfficerDecisionError"] = result.Message;
        }

        return RedirectToAction(nameof(Officer));
    }

    private async Task<AdminAccountRoleSummary> GetAccountSummaryAsync(string role, DateTimeOffset now)
    {
        var users = await userManager.GetUsersInRoleAsync(role);
        var active = users.Count(user => EmployeeAccountSecurity.IsActive(user, now));
        var temporarilyLocked = users.Count(user => EmployeeAccountSecurity.IsTemporarilyLocked(user, now));
        return new AdminAccountRoleSummary(role, users.Count, active, users.Count - active, temporarilyLocked);
    }

    private static ApiDataSectionViewModel<TTarget> MapSection<TSource, TTarget>(
        ApiDataSectionViewModel<TSource> source,
        IReadOnlyList<TTarget> items)
    {
        if (source.State is not (ApiReadState.Success or ApiReadState.Empty))
        {
            return new ApiDataSectionViewModel<TTarget> { State = source.State, Message = source.Message };
        }

        return new ApiDataSectionViewModel<TTarget>
        {
            State = items.Count == 0 ? ApiReadState.Empty : ApiReadState.Success,
            Items = items,
            Message = string.Empty
        };
    }

    private static string GetUnavailableNotice<T>(ApiDataSectionViewModel<T> section, string fallback) =>
        section.State is ApiReadState.Success or ApiReadState.Empty
            ? string.Empty
            : string.IsNullOrWhiteSpace(section.Message) ? fallback : section.Message;

    private static ApiDataSectionViewModel<T> ToFilteredSection<T>(IReadOnlyList<T> items)
    {
        return new ApiDataSectionViewModel<T>
        {
            State = items.Count == 0 ? ApiReadState.Empty : ApiReadState.Success,
            Items = items
        };
    }

    private static ApiDataSectionViewModel<T> ToFilteredSection<T>(
        IReadOnlyList<T> items,
        ApiDataSectionViewModel<T> source)
    {
        if (source.State is not (ApiReadState.Success or ApiReadState.Empty))
        {
            return new ApiDataSectionViewModel<T> { State = source.State, Message = source.Message };
        }

        return ToFilteredSection(items);
    }

    private static ApiDataSectionViewModel<T> ToSection<T>(ApiReadResult<IReadOnlyList<T>> result) =>
        new()
        {
            State = result.State,
            Items = result.Data ?? Array.Empty<T>(),
            Message = result.Message ?? string.Empty
        };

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

    private static DashboardMetricViewModel ToMetric<T>(
        string title,
        ApiDataSectionViewModel<T> section) =>
        new()
        {
            Title = title,
            State = section.State,
            Count = section.RecordCount,
            Message = section.Message
        };

    private static DashboardMetricViewModel ToMetric(string title, int count) =>
        new()
        {
            Title = title,
            State = count == 0 ? ApiReadState.Empty : ApiReadState.Success,
            Count = count,
            Message = "Identity accounts"
        };
}
