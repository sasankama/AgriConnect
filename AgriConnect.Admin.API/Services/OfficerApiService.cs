using System.Net.Http.Json;

namespace AgriConnect.Admin.API.Services
{
    public class OfficerApiService
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public OfficerApiService(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public async Task<bool> ApplyDecisionChangeAsync(
            int officerVerificationId,
            string newStatus,
            string adminId,
            string reason,
            string? remarks)
        {
            var client = _httpClientFactory.CreateClient("OfficerApi");

            var request = new
            {
                newStatus,
                adminId,
                reason,
                remarks
            };

            var response = await client.PutAsJsonAsync(
                $"api/OfficerVerifications/{officerVerificationId}/admin-change",
                request);

            return response.IsSuccessStatusCode;
        }
    }
}