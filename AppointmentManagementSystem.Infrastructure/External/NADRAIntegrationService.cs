// AppointmentManagementSystem.Infrastructure/External/NADRAIntegrationService.cs
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.External
{
    public class NADRAIntegrationService : INADRAIntegrationService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public NADRAIntegrationService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<NADRAResponse> VerifyCNICAsync(string cnic, string name, DateTime? dob = null)
        {
            try
            {
                var apiUrl = _configuration["NADRA:ApiUrl"];
                var apiKey = _configuration["NADRA:ApiKey"];

                var request = new NADRAVerificationRequest
                {
                    CNIC = cnic,
                    FullName = name,
                    DateOfBirth = dob
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(request),
                    Encoding.UTF8,
                    "application/json");

                _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

                var response = await _httpClient.PostAsync($"{apiUrl}/verify-cnic", content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<NADRAResponse>(responseContent);
                }

                return new NADRAResponse
                {
                    Success = false,
                    Message = "NADRA verification failed"
                };
            }
            catch (Exception ex)
            {
                return new NADRAResponse
                {
                    Success = false,
                    Message = $"NADRA verification error: {ex.Message}"
                };
            }
        }

        public async Task<NADRAResponse> VerifyBiometricAsync(string cnic, byte[] biometricData)
        {
            try
            {
                var apiUrl = _configuration["NADRA:ApiUrl"];
                var apiKey = _configuration["NADRA:ApiKey"];

                var request = new NADRABiometricRequest
                {
                    CNIC = cnic,
                    BiometricData = Convert.ToBase64String(biometricData),
                    Timestamp = DateTime.UtcNow
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(request),
                    Encoding.UTF8,
                    "application/json");

                _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

                var response = await _httpClient.PostAsync($"{apiUrl}/verify-biometric", content);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<NADRAResponse>(responseContent);
                }

                return new NADRAResponse
                {
                    Success = false,
                    Message = "Biometric verification failed"
                };
            }
            catch (Exception ex)
            {
                return new NADRAResponse
                {
                    Success = false,
                    Message = $"Biometric verification error: {ex.Message}"
                };
            }
        }
    }
}