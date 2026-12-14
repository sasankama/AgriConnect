using System.Net.Http.Json;
using AgriConnect.Officer.API.DTOs;

namespace AgriConnect.Officer.API.Services
{
    public class FarmerApiService
    {
        private readonly HttpClient _httpClient;

        public FarmerApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<FarmerSupplyRequestDto>?> GetSupplyRequestsAsync()
        {
            return await _httpClient.GetFromJsonAsync<List<FarmerSupplyRequestDto>>(
                "api/SupplyRequests");
        }

        public async Task<FarmerSupplyRequestDto?> GetSupplyRequestByIdAsync(int id)
        {
            return await _httpClient.GetFromJsonAsync<FarmerSupplyRequestDto>(
                $"api/SupplyRequests/{id}");
        }
    }
}