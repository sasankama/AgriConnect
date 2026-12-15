using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace AgriConnect.Web.Services;

public sealed class CropListingApiModel
{
    public int Id { get; init; }
    public string FarmerId { get; init; } = string.Empty;
    public string CropName { get; init; } = string.Empty;
    public decimal QuantityKg { get; init; }
    public decimal PricePerKg { get; init; }
    public string Description { get; init; } = string.Empty;
    public DateTime PostedDate { get; init; }
}

public sealed class SupplyRequestApiModel
{
    public int Id { get; init; }
    public string FarmerId { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public string DeliveryLocation { get; init; } = string.Empty;
    public DateTime PreferredDate { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class OrderConfirmationApiModel
{
    public int Id { get; init; }
    public string FarmerId { get; init; } = string.Empty;
    public string SupplierQuotationId { get; init; } = string.Empty;
    public DateTime ConfirmedAt { get; init; }
    public string Status { get; init; } = string.Empty;
}

public sealed class SupplierInventoryApiModel
{
    public int Id { get; init; }
    public string SupplierId { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public decimal AvailableQuantity { get; init; }
    public decimal UnitPrice { get; init; }
    public DateTime LastUpdated { get; init; }
}

public sealed class SupplierQuotationApiModel
{
    public int Id { get; init; }
    public string SupplierId { get; init; } = string.Empty;
    public int SupplyRequestId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal TotalPrice { get; init; }
    public DateTime QuotationDate { get; init; }
    public string Status { get; init; } = string.Empty;
}

public sealed class DeliveryStatusApiModel
{
    public int Id { get; init; }
    public int SupplierQuotationId { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime UpdatedAt { get; init; }
    public string? Remarks { get; init; }
}

public sealed class OfficerVerificationApiModel
{
    public int Id { get; init; }
    public int SupplyRequestId { get; init; }
    public int? SupplierQuotationId { get; init; }
    public string OfficerId { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? Remarks { get; init; }
    public DateTime? VerifiedAt { get; init; }
}

public sealed class OfficerDecisionHistoryApiModel
{
    public int Id { get; init; }
    public int OfficerVerificationId { get; init; }
    public string PreviousStatus { get; init; } = string.Empty;
    public string NewStatus { get; init; } = string.Empty;
    public int? PreviousSupplierQuotationId { get; init; }
    public int? NewSupplierQuotationId { get; init; }
    public string? PreviousRemarks { get; init; }
    public string? NewRemarks { get; init; }
    public string ChangedByAdminId { get; init; } = string.Empty;
    public string ChangeReason { get; init; } = string.Empty;
    public DateTime ChangedAt { get; init; }
}

public sealed class OfficerFarmerRequestApiModel
{
    public int Id { get; init; }
    public string FarmerId { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public string DeliveryLocation { get; init; } = string.Empty;
    public DateTime PreferredDate { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class DecisionChangeRequestApiModel
{
    public int Id { get; init; }
    public int OfficerVerificationId { get; init; }
    public string OfficerId { get; init; } = string.Empty;
    public string RequestedStatus { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string AdminStatus { get; init; } = string.Empty;
    public string? ReviewedBy { get; init; }
    public string? AdminRemarks { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? ReviewedAt { get; init; }
}

public enum ApiReadState
{
    Success,
    Empty,
    Unavailable,
    NotFound,
    Rejected,
    InvalidResponse,
    Error
}

public sealed record ApiReadResult<T>(ApiReadState State, T? Data = default, string? Message = null)
{
    public bool HasData => State == ApiReadState.Success;
}

public sealed record OfficerDecisionWriteResult(bool Success, string Message);
public sealed record ApiWriteResult(bool Success, string Message);

public abstract class ApiReadClientBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private readonly HttpClient _httpClient;
    private readonly ILogger _logger;

    protected ApiReadClientBase(HttpClient httpClient, ILogger logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    protected async Task<ApiReadResult<IReadOnlyList<T>>> GetCollectionAsync<T>(
        string endpoint,
        CancellationToken cancellationToken,
        Action<HttpRequestMessage>? configureRequest = null)
    {
        var response = await GetAsync<List<T>>(endpoint, cancellationToken, configureRequest);
        if (response.State != ApiReadState.Success || response.Data is null)
        {
            return new ApiReadResult<IReadOnlyList<T>>(response.State, Message: response.Message);
        }

        return response.Data.Count == 0
            ? new ApiReadResult<IReadOnlyList<T>>(ApiReadState.Empty, Array.Empty<T>())
            : new ApiReadResult<IReadOnlyList<T>>(ApiReadState.Success, response.Data);
    }

    protected async Task<ApiReadResult<T>> GetItemAsync<T>(string endpoint, CancellationToken cancellationToken)
    {
        return await GetAsync<T>(endpoint, cancellationToken);
    }

    private async Task<ApiReadResult<T>> GetAsync<T>(
        string endpoint,
        CancellationToken cancellationToken,
        Action<HttpRequestMessage>? configureRequest = null)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            configureRequest?.Invoke(request);
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var state = response.StatusCode switch
                {
                    System.Net.HttpStatusCode.NotFound => ApiReadState.NotFound,
                    System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden => ApiReadState.Rejected,
                    System.Net.HttpStatusCode.InternalServerError or System.Net.HttpStatusCode.BadGateway or System.Net.HttpStatusCode.ServiceUnavailable => ApiReadState.Unavailable,
                    _ => ApiReadState.Error
                };

                _logger.LogWarning("API read {Endpoint} returned HTTP {StatusCode}.", endpoint, (int)response.StatusCode);
                return new ApiReadResult<T>(state, Message: state switch
                {
                    ApiReadState.NotFound => "The requested record was not found.",
                    ApiReadState.Rejected => "The data service did not authorize this request.",
                    ApiReadState.Unavailable => "The data service is temporarily unavailable. Please try again later.",
                    _ => "The data service returned an unsuccessful response."
                });
            }

            var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            return data is null
                ? new ApiReadResult<T>(ApiReadState.InvalidResponse, Message: "The data service returned an empty or invalid response.")
                : new ApiReadResult<T>(ApiReadState.Success, data);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("API read {Endpoint} timed out.", endpoint);
            return new ApiReadResult<T>(ApiReadState.Unavailable, Message: "The data service took too long to respond. Please try again.");
        }
        catch (HttpRequestException)
        {
            _logger.LogWarning("API read {Endpoint} could not reach its configured data service.", endpoint);
            return new ApiReadResult<T>(ApiReadState.Unavailable, Message: "The data service is currently unavailable. Please try again later.");
        }
        catch (JsonException)
        {
            _logger.LogWarning("API read {Endpoint} returned an invalid JSON response.", endpoint);
            return new ApiReadResult<T>(ApiReadState.InvalidResponse, Message: "The data service returned data in an unexpected format.");
        }
    }

    protected async Task<ApiWriteResult> PostAsync<T>(string endpoint, T value, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync(endpoint, value, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return new ApiWriteResult(true, "Submitted successfully.");
            }

            var message = response.StatusCode switch
            {
                System.Net.HttpStatusCode.BadRequest => "The data service rejected the submitted details. Check the form and try again.",
                System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden => "The data service did not authorize this submission.",
                System.Net.HttpStatusCode.NotFound => "The related record was not found.",
                System.Net.HttpStatusCode.Conflict => "This submission conflicts with an existing record.",
                _ => "The data service could not save this submission. Please try again later."
            };

            _logger.LogWarning("API write {Endpoint} returned HTTP {StatusCode}.", endpoint, (int)response.StatusCode);
            return new ApiWriteResult(false, message);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("API write {Endpoint} timed out.", endpoint);
            return new ApiWriteResult(false, "The data service took too long to respond. Please try again.");
        }
        catch (HttpRequestException)
        {
            _logger.LogWarning("API write {Endpoint} could not reach its configured data service.", endpoint);
            return new ApiWriteResult(false, "The data service is currently unavailable. Please try again later.");
        }
    }
}

public sealed class FarmerApiReadClient(HttpClient httpClient, ILogger<FarmerApiReadClient> logger)
    : ApiReadClientBase(httpClient, logger)
{
    public Task<ApiReadResult<IReadOnlyList<CropListingApiModel>>> GetCropListingsAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<CropListingApiModel>("api/CropListings", cancellationToken);

    public Task<ApiReadResult<IReadOnlyList<SupplyRequestApiModel>>> GetSupplyRequestsAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<SupplyRequestApiModel>("api/SupplyRequests", cancellationToken);

    public Task<ApiReadResult<IReadOnlyList<OrderConfirmationApiModel>>> GetOrderConfirmationsAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<OrderConfirmationApiModel>("api/OrderConfirmations", cancellationToken);

    public Task<ApiWriteResult> CreateSupplyRequestAsync(
        string farmerId,
        string itemName,
        decimal quantity,
        string deliveryLocation,
        DateTime preferredDate,
        CancellationToken cancellationToken)
        => PostAsync("api/SupplyRequests", new
        {
            FarmerId = farmerId,
            ItemName = itemName,
            Quantity = quantity,
            DeliveryLocation = deliveryLocation,
            PreferredDate = preferredDate
        }, cancellationToken);

    public Task<ApiWriteResult> CreateCropListingAsync(
        string farmerId,
        string cropName,
        decimal quantityKg,
        decimal pricePerKg,
        string description,
        CancellationToken cancellationToken)
        => PostAsync("api/CropListings", new
        {
            FarmerId = farmerId,
            CropName = cropName,
            QuantityKg = quantityKg,
            PricePerKg = pricePerKg,
            Description = description
        }, cancellationToken);

    public Task<ApiWriteResult> CreateOrderConfirmationAsync(
        string farmerId,
        string supplierQuotationId,
        CancellationToken cancellationToken)
        => PostAsync("api/OrderConfirmations", new
        {
            FarmerId = farmerId,
            SupplierQuotationId = supplierQuotationId,
            Status = "Confirmed"
        }, cancellationToken);
}

public sealed class SupplierApiReadClient(HttpClient httpClient, ILogger<SupplierApiReadClient> logger)
    : ApiReadClientBase(httpClient, logger)
{
    public Task<ApiReadResult<IReadOnlyList<SupplierInventoryApiModel>>> GetInventoryAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<SupplierInventoryApiModel>("api/SupplierInventory", cancellationToken);

    public Task<ApiReadResult<IReadOnlyList<SupplierQuotationApiModel>>> GetQuotationsAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<SupplierQuotationApiModel>("api/SupplierQuotation", cancellationToken);

    public Task<ApiReadResult<IReadOnlyList<DeliveryStatusApiModel>>> GetDeliveryStatusesAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<DeliveryStatusApiModel>("api/DeliveryStatus", cancellationToken);

    public Task<ApiWriteResult> CreateInventoryAsync(
        string supplierId,
        string productName,
        decimal availableQuantity,
        decimal unitPrice,
        CancellationToken cancellationToken)
        => PostAsync("api/SupplierInventory", new
        {
            SupplierId = supplierId,
            ProductName = productName,
            AvailableQuantity = availableQuantity,
            UnitPrice = unitPrice
        }, cancellationToken);

    public Task<ApiWriteResult> CreateQuotationAsync(
        string supplierId,
        int supplyRequestId,
        string productName,
        decimal quantity,
        decimal unitPrice,
        CancellationToken cancellationToken)
        => PostAsync("api/SupplierQuotation", new
        {
            SupplierId = supplierId,
            SupplyRequestId = supplyRequestId,
            ProductName = productName,
            Quantity = quantity,
            UnitPrice = unitPrice
        }, cancellationToken);
}

public sealed class OfficerApiReadClient(
    HttpClient httpClient,
    ILogger<OfficerApiReadClient> logger,
    IConfiguration configuration)
    : ApiReadClientBase(httpClient, logger)
{
    public Task<ApiReadResult<IReadOnlyList<OfficerVerificationApiModel>>> GetVerificationsAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<OfficerVerificationApiModel>("api/OfficerVerifications", cancellationToken);

    public Task<ApiReadResult<IReadOnlyList<OfficerDecisionHistoryApiModel>>> GetDecisionHistoryAsync(CancellationToken cancellationToken)
    {
        var secret = configuration["InternalDecisionHistory:Secret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            logger.LogError("The internal Officer decision-history secret is not configured.");
            return Task.FromResult(new ApiReadResult<IReadOnlyList<OfficerDecisionHistoryApiModel>>(
                ApiReadState.Unavailable,
                Message: "Decision history is not configured. Please contact support."));
        }

        return GetCollectionAsync<OfficerDecisionHistoryApiModel>(
            "api/OfficerVerifications/decision-history",
            cancellationToken,
            request => request.Headers.Add("X-Internal-Decision-History-Key", secret));
    }

    public Task<ApiReadResult<IReadOnlyList<OfficerFarmerRequestApiModel>>> GetFarmerRequestsAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<OfficerFarmerRequestApiModel>("api/ExternalRequests", cancellationToken);

    public Task<OfficerDecisionWriteResult> DecideSupplyRequestAsync(
        int supplyRequestId,
        string officerId,
        string status,
        string? remarks,
        CancellationToken cancellationToken)
        => PostDecisionAsync($"api/OfficerVerifications/supply-request/{supplyRequestId}/decision", officerId, status, remarks, cancellationToken);

    public Task<OfficerDecisionWriteResult> DecideSupplierQuotationAsync(
        int quotationId,
        string officerId,
        string status,
        string? remarks,
        CancellationToken cancellationToken)
        => PostDecisionAsync($"api/OfficerVerifications/supplier-quotation/{quotationId}/decision", officerId, status, remarks, cancellationToken);

    private async Task<OfficerDecisionWriteResult> PostDecisionAsync(
        string endpoint,
        string officerId,
        string status,
        string? remarks,
        CancellationToken cancellationToken)
    {
        var secret = configuration["InternalDecision:Secret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            logger.LogError("The internal Officer decision secret is not configured.");
            return new OfficerDecisionWriteResult(false, "Officer decision service is not configured. Please contact support.");
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(new
                {
                    Status = status,
                    Remarks = remarks
                })
            };
            request.Headers.Add("X-Internal-Api-Key", secret);
            request.Headers.Add("X-Internal-Officer-Id", officerId);

            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return new OfficerDecisionWriteResult(true, "Decision saved successfully.");
            }

            var message = response.StatusCode switch
            {
                System.Net.HttpStatusCode.BadRequest => "The decision could not be validated. Check the status and remarks.",
                System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden => "The decision service rejected this Officer request.",
                System.Net.HttpStatusCode.NotFound => "The source request or quotation was not found.",
                System.Net.HttpStatusCode.Conflict => "A decision already exists for this record.",
                _ => "The decision service is temporarily unavailable. Please try again."
            };

            logger.LogWarning("Officer decision {Endpoint} returned HTTP {StatusCode}.", endpoint, (int)response.StatusCode);
            return new OfficerDecisionWriteResult(false, message);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Officer decision {Endpoint} timed out.", endpoint);
            return new OfficerDecisionWriteResult(false, "The decision service took too long to respond. Please try again.");
        }
        catch (HttpRequestException)
        {
            logger.LogWarning("Officer decision {Endpoint} could not reach the configured service.", endpoint);
            return new OfficerDecisionWriteResult(false, "The decision service is temporarily unavailable. Please try again.");
        }
    }
}

public sealed class AdminApiReadClient(
    HttpClient httpClient,
    ILogger<AdminApiReadClient> logger,
    IConfiguration configuration)
    : ApiReadClientBase(httpClient, logger)
{
    public Task<ApiReadResult<IReadOnlyList<DecisionChangeRequestApiModel>>> GetDecisionChangeRequestsAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<DecisionChangeRequestApiModel>("api/DecisionChangeRequests", cancellationToken);

    public Task<ApiReadResult<DecisionChangeRequestApiModel>> GetDecisionChangeRequestAsync(int id, CancellationToken cancellationToken)
        => GetItemAsync<DecisionChangeRequestApiModel>($"api/DecisionChangeRequests/{id}", cancellationToken);

    public async Task<ApiWriteResult> ReviewDecisionChangeRequestAsync(
        int id,
        string adminId,
        string status,
        string? remarks,
        CancellationToken cancellationToken)
    {
        var secret = configuration["InternalAdminReview:Secret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            logger.LogError("The internal Admin review secret is not configured.");
            return new ApiWriteResult(false, "Admin review service is not configured. Please contact support.");
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, $"api/DecisionChangeRequests/{id}/review")
            {
                Content = JsonContent.Create(new
                {
                    AdminId = adminId,
                    Status = status,
                    Remarks = remarks
                })
            };
            request.Headers.Add("X-Internal-Admin-Review-Key", secret);

            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return new ApiWriteResult(true, "Decision change request reviewed successfully.");
            }

            var message = response.StatusCode switch
            {
                System.Net.HttpStatusCode.BadRequest => "The review details were invalid. Check the decision and remarks.",
                System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden => "The Admin review service rejected this request.",
                System.Net.HttpStatusCode.NotFound => "The decision change request was not found.",
                System.Net.HttpStatusCode.Conflict => "This decision change request has already been reviewed.",
                System.Net.HttpStatusCode.BadGateway => "The Officer API could not apply the requested decision change. The request remains pending.",
                _ => "The Admin review service is temporarily unavailable. Please try again."
            };

            logger.LogWarning("Admin review request {RequestId} returned HTTP {StatusCode}.", id, (int)response.StatusCode);
            return new ApiWriteResult(false, message);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Admin review request {RequestId} timed out.", id);
            return new ApiWriteResult(false, "The Admin review service took too long to respond. Please try again.");
        }
        catch (HttpRequestException)
        {
            logger.LogWarning("Admin review request {RequestId} could not reach its configured service.", id);
            return new ApiWriteResult(false, "The Admin review service is temporarily unavailable. Please try again.");
        }
    }
}
