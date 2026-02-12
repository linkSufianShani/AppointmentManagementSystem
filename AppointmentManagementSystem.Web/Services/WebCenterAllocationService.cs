// AppointmentManagementSystem.Web/Services/WebCenterAllocationService.cs
using AppointmentManagementSystem.Core.Interfaces;
using AppointmentManagementSystem.Core.Services;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebCenterAllocationService : ICenterAllocationService
    {
        private readonly IApiClientService _apiClient;

        public WebCenterAllocationService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<Guid?> AllocateCenterAsync(Guid userId, string city, bool isRetake)
        {
            var response = await _apiClient.PostAsync<Guid?>("/api/trainingcenters/allocate", new { userId, city, isRetake });
            return response.Data;
        }

        public async Task ReallocateCentersAsync(string city = null)
        {
            var query = city != null ? $"?city={city}" : "";
            await _apiClient.PostAsync<object>($"/api/trainingcenters/allocation/reallocate{query}", null);
        }

        public async Task<Dictionary<string, int>> GetAllocationDistributionAsync(string city)
        {
            var response = await _apiClient.GetAsync<Dictionary<string, int>>($"/api/trainingcenters/allocation/distribution/{city}");
            return response.Data ?? new Dictionary<string, int>();
        }

        public async Task UpdateAllocationWeightsAsync(Dictionary<Guid, int> weights)
        {
            await _apiClient.PostAsync<object>("/api/trainingcenters/allocation/weights", weights);
        }
    }
}