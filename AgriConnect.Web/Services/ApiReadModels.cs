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
        CancellationToken cancellationToken)
    {
        var response = await GetAsync<List<T>>(endpoint, cancellationToken);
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

    private async Task<ApiReadResult<T>> GetAsync<T>(string endpoint, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.GetAsync(endpoint, cancellationToken);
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
}

public sealed class OfficerApiReadClient(HttpClient httpClient, ILogger<OfficerApiReadClient> logger)
    : ApiReadClientBase(httpClient, logger)
{
    public Task<ApiReadResult<IReadOnlyList<OfficerVerificationApiModel>>> GetVerificationsAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<OfficerVerificationApiModel>("api/OfficerVerifications", cancellationToken);

    public Task<ApiReadResult<IReadOnlyList<OfficerFarmerRequestApiModel>>> GetFarmerRequestsAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<OfficerFarmerRequestApiModel>("api/ExternalRequests", cancellationToken);
}

public sealed class AdminApiReadClient(HttpClient httpClient, ILogger<AdminApiReadClient> logger)
    : ApiReadClientBase(httpClient, logger)
{
    public Task<ApiReadResult<IReadOnlyList<DecisionChangeRequestApiModel>>> GetDecisionChangeRequestsAsync(CancellationToken cancellationToken)
        => GetCollectionAsync<DecisionChangeRequestApiModel>("api/DecisionChangeRequests", cancellationToken);

    public Task<ApiReadResult<DecisionChangeRequestApiModel>> GetDecisionChangeRequestAsync(int id, CancellationToken cancellationToken)
        => GetItemAsync<DecisionChangeRequestApiModel>($"api/DecisionChangeRequests/{id}", cancellationToken);
}
