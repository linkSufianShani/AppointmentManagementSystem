// AppointmentManagementSystem.Web/Services/WebPaymentService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebPaymentService : IPaymentService
    {
        private readonly IApiClientService _apiClient;

        public WebPaymentService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<ApiResponse<PaymentResponse>> ProcessPaymentAsync(PaymentRequest request)
        {
            return await _apiClient.PostAsync<PaymentResponse>("/api/payment/process", request);
        }

        public async Task<ApiResponse<bool>> VerifyPaymentAsync(string transactionId)
        {
            return await _apiClient.PostAsync<bool>("/api/payment/verify", new { transactionId });
        }

        public async Task<ApiResponse<PaymentStatusDto>> GetPaymentStatusAsync(Guid appointmentId)
        {
            return await _apiClient.GetAsync<PaymentStatusDto>($"/api/payment/status/{appointmentId}");
        }

        public async Task<ApiResponse<bool>> RefundPaymentAsync(Guid appointmentId, string reason)
        {
            return await _apiClient.PostAsync<bool>($"/api/payment/refund/{appointmentId}", new { reason });
        }

        public async Task<ApiResponse<IEnumerable<PaymentHistoryDto>>> GetPaymentHistoryAsync(Guid userId)
        {
            var response = await _apiClient.GetAsync<List<PaymentHistoryDto>>($"/api/payment/history/{userId}");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<PaymentHistoryDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<PaymentHistoryDto>>.ErrorResponse(response.Message);
        }
    }
}