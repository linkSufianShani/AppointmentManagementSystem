// AppointmentManagementSystem.Core/Interfaces/IAppointmentService.cs
using AppointmentManagementSystem.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface IAppointmentService
    {
        Task<ApiResponse<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentRequest request, Guid userId);
        Task<ApiResponse<AppointmentDto>> GetAppointmentByIdAsync(Guid appointmentId);
        Task<ApiResponse<List<AppointmentDto>>> GetUserAppointmentsAsync(Guid userId);
        Task<ApiResponse<IEnumerable<AvailableSlotDto>>> GetAvailableSlotsAsync(SlotAvailabilityRequest request);
        Task<ApiResponse<AppointmentDto>> CancelAppointmentAsync(Guid appointmentId, Guid userId);
        Task<ApiResponse<AppointmentDto>> ConfirmPaymentAsync(Core.DTOs.PaymentRequest request);
        Task<ApiResponse<AppointmentDto>> RescheduleAppointmentAsync(RescheduleAppointmentRequest request, Guid adminId);
        Task<ApiResponse<bool>> ReleaseExpiredSlotsAsync();
        Task<ApiResponse<IEnumerable<AppointmentDto>>> GetCenterAppointmentsAsync(Guid centerId, DateTime date);
        Task<ApiResponse<bool>> MarkAttendanceAsync(Guid appointmentId, bool isPresent);
        Task<ApiResponse<bool>> MarkAsNoShowAsync(Guid appointmentId);
        Task<ApiResponse<AppointmentDto>> GetAppointmentByCNICAsync(string cnic);
        Task<ApiResponse<IEnumerable<AppointmentDto>>> GetAppointmentsByDateRangeAsync(DateTime startDate, DateTime endDate);
    }
}