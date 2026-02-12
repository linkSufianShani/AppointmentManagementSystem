// AppointmentManagementSystem.Web/Services/WebAppointmentService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;

namespace AppointmentManagementSystem.Web.Services
{
    public class WebAppointmentService : IAppointmentService
    {
        private readonly IApiClientService _apiClient;

        public WebAppointmentService(IApiClientService apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<ApiResponse<IEnumerable<AppointmentDto>>> GetUserAppointmentsAsync(Guid userId)
        {
            var response = await _apiClient.GetAsync<List<AppointmentDto>>($"/api/appointments/user/{userId}");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<AppointmentDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<AppointmentDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<AppointmentDto>> GetAppointmentByIdAsync(Guid appointmentId)
        {
            return await _apiClient.GetAsync<AppointmentDto>($"/api/appointments/{appointmentId}");
        }

        public async Task<ApiResponse<IEnumerable<AppointmentDto>>> GetCenterAppointmentsAsync(Guid centerId, DateTime date)
        {
            var response = await _apiClient.GetAsync<List<AppointmentDto>>($"/api/appointments/center/{centerId}?date={date:yyyy-MM-dd}");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<AppointmentDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<AppointmentDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<IEnumerable<AppointmentDto>>> GetAppointmentsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            var response = await _apiClient.GetAsync<List<AppointmentDto>>($"/api/appointments?startDate={startDate:yyyy-MM-dd}&endDate={endDate:yyyy-MM-dd}");
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<AppointmentDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<AppointmentDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<IEnumerable<AvailableSlotDto>>> GetAvailableSlotsAsync(SlotAvailabilityRequest request)
        {
            var response = await _apiClient.PostAsync<List<AvailableSlotDto>>("/api/appointments/available-slots", request);
            if (response.Success && response.Data != null)
            {
                return ApiResponse<IEnumerable<AvailableSlotDto>>.SuccessResponse(response.Data, response.Message);
            }
            return ApiResponse<IEnumerable<AvailableSlotDto>>.ErrorResponse(response.Message);
        }

        public async Task<ApiResponse<AppointmentDto>> GetAppointmentByCNICAsync(string cnic)
        {
            return await _apiClient.GetAsync<AppointmentDto>($"/api/appointments/by-cnic/{cnic}");
        }

        public async Task<ApiResponse<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentRequest request, Guid userId)
        {
            return await _apiClient.PostAsync<AppointmentDto>("/api/appointments", request);
        }

        public async Task<ApiResponse<AppointmentDto>> CancelAppointmentAsync(Guid appointmentId, Guid userId)
        {
            return await _apiClient.DeleteAsync<AppointmentDto>($"/api/appointments/{appointmentId}");
        }

        public async Task<ApiResponse<AppointmentDto>> ConfirmPaymentAsync(PaymentRequest request)
        {
            return await _apiClient.PostAsync<AppointmentDto>("/api/appointments/confirm-payment", request);
        }

        public async Task<ApiResponse<AppointmentDto>> RescheduleAppointmentAsync(RescheduleAppointmentRequest request, Guid adminId)
        {
            return await _apiClient.PostAsync<AppointmentDto>("/api/appointments/reschedule", request);
        }

        public async Task<ApiResponse<bool>> ReleaseExpiredSlotsAsync()
        {
            return await _apiClient.PostAsync<bool>("/api/appointments/release-expired-slots", null);
        }

        public async Task<ApiResponse<bool>> MarkAttendanceAsync(Guid appointmentId, bool isPresent)
        {
            return await _apiClient.PostAsync<bool>($"/api/appointments/mark-attendance/{appointmentId}", new { isPresent });
        }

        public async Task<ApiResponse<bool>> MarkAsNoShowAsync(Guid appointmentId)
        {
            return await _apiClient.PostAsync<bool>($"/api/appointments/mark-noshow/{appointmentId}", null);
        }

        Task<ApiResponse<List<AppointmentDto>>> IAppointmentService.GetUserAppointmentsAsync(Guid userId)
        {
            throw new NotImplementedException();
        }
    }
}