using System.Net.Http.Json;
using AgriConnect.Officer.API.DTOs;

namespace AgriConnect.Officer.API.Services
{
    public class SupplierApiService
    {
        private readonly HttpClient _httpClient;

        public SupplierApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<SupplierQuotationDto>?> GetQuotationsAsync()
        {
            return await _httpClient.GetFromJsonAsync<List<SupplierQuotationDto>>(
                "api/SupplierQuotations");
        }

        public async Task<SupplierQuotationDto?> GetQuotationByIdAsync(int id)
        {
            return await _httpClient.GetFromJsonAsync<SupplierQuotationDto>(
                $"api/SupplierQuotations/{id}");
        }
    }
}