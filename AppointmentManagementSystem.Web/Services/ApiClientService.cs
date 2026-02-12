// AppointmentManagementSystem.Web/Services/ApiClientService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Web.Models;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json;

namespace AppointmentManagementSystem.Web.Services
{
    public interface IApiClientService
    {
        Task<ApiResponse<T>> GetAsync<T>(string endpoint);
        Task<ApiResponse<T>> PostAsync<T>(string endpoint, object data);
        Task<ApiResponse<T>> PutAsync<T>(string endpoint, object data);
        Task<ApiResponse<T>> DeleteAsync<T>(string endpoint);
    }

    public class ApiClientService : IApiClientService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ApiSettings _apiSettings;

        public ApiClientService(
            HttpClient httpClient,
            IHttpContextAccessor httpContextAccessor,
            IOptions<ApiSettings> apiSettings)
        {
            _httpClient = httpClient;
            _httpContextAccessor = httpContextAccessor;
            _apiSettings = apiSettings.Value;

            // Configure HttpClient
            _httpClient.BaseAddress = new Uri(_apiSettings.BaseUrl);
            _httpClient.Timeout = TimeSpan.FromSeconds(_apiSettings.TimeoutSeconds);
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
        }

        private void AddAuthHeader()
        {
            // Get JWT token from cookie
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["AuthToken"];
            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            // Optionally add API key
            if (!string.IsNullOrEmpty(_apiSettings.ApiKey))
            {
                _httpClient.DefaultRequestHeaders.Add("X-API-Key", _apiSettings.ApiKey);
            }
        }

        public async Task<ApiResponse<T>> GetAsync<T>(string endpoint)
        {
            try
            {
                AddAuthHeader();
                var response = await _httpClient.GetAsync(endpoint);
                return await HandleResponse<T>(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<T>.ErrorResponse($"API Error: {ex.Message}");
            }
        }

        public async Task<ApiResponse<T>> PostAsync<T>(string endpoint, object data)
        {
            try
            {
                AddAuthHeader();
                var response = await _httpClient.PostAsJsonAsync(endpoint, data);
                return await HandleResponse<T>(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<T>.ErrorResponse($"API Error: {ex.Message}");
            }
        }

        public async Task<ApiResponse<T>> PutAsync<T>(string endpoint, object data)
        {
            try
            {
                AddAuthHeader();
                var response = await _httpClient.PutAsJsonAsync(endpoint, data);
                return await HandleResponse<T>(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<T>.ErrorResponse($"API Error: {ex.Message}");
            }
        }

        public async Task<ApiResponse<T>> DeleteAsync<T>(string endpoint)
        {
            try
            {
                AddAuthHeader();
                var response = await _httpClient.DeleteAsync(endpoint);
                return await HandleResponse<T>(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<T>.ErrorResponse($"API Error: {ex.Message}");
            }
        }

        private async Task<ApiResponse<T>> HandleResponse<T>(HttpResponseMessage response)
        {
            var content = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                try
                {
                    var result = JsonSerializer.Deserialize<ApiResponse<T>>(content, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                    return result ?? ApiResponse<T>.ErrorResponse("Invalid response format");
                }
                catch (JsonException)
                {
                    // Try to parse error response
                    try
                    {
                        var errorResponse = JsonSerializer.Deserialize<ApiResponse<object>>(content, new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });
                        return ApiResponse<T>.ErrorResponse(errorResponse?.Message ?? "Failed to parse response");
                    }
                    catch
                    {
                        return ApiResponse<T>.ErrorResponse("Failed to parse response");
                    }
                }
            }
            else
            {
                try
                {
                    var errorResponse = JsonSerializer.Deserialize<ApiResponse<object>>(content, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                    return ApiResponse<T>.ErrorResponse(errorResponse?.Message ?? $"API returned {response.StatusCode}");
                }
                catch
                {
                    return ApiResponse<T>.ErrorResponse($"API returned {response.StatusCode}: {content}");
                }
            }
        }
    }
}