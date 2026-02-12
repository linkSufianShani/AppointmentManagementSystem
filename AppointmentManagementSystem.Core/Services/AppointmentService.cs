// AppointmentManagementSystem.Core/Services/AppointmentService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class AppointmentService : IAppointmentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IConfiguration _configuration;
        private readonly INotificationService _notificationService;
        private readonly IAuditService _auditService;
        private readonly IPaymentService _paymentService;

        public AppointmentService(
            IUnitOfWork unitOfWork,
            IConfiguration configuration,
            INotificationService notificationService,
            IAuditService auditService,
            IPaymentService paymentService)
        {
            _unitOfWork = unitOfWork;
            _configuration = configuration;
            _notificationService = notificationService;
            _auditService = auditService;
            _paymentService = paymentService;
        }

        public async Task<ApiResponse<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentRequest request, Guid userId)
        {
            try
            {
                // Check if user already has an active appointment
                if (await _unitOfWork.Appointments.HasActiveAppointmentAsync(userId))
                    return ApiResponse<AppointmentDto>.ErrorResponse("You already have an active appointment");

                // Get user
                var user = await _unitOfWork.Users.GetByIdAsync(userId);
                if (user == null)
                    return ApiResponse<AppointmentDto>.ErrorResponse("User not found");

                // Validate CNIC
                if (user.CNIC != request.CNIC)
                    return ApiResponse<AppointmentDto>.ErrorResponse("CNIC does not match registered user");

                // Get next available slot
                var slot = await _unitOfWork.AppointmentSlots.GetNextAvailableSlotAsync(request.City, request.PreferredDate);
                if (slot == null)
                    return ApiResponse<AppointmentDto>.ErrorResponse("No available slots found for the selected city and date");

                // Check center capacity
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(slot.TrainingCenterId);
                if (center.CurrentAllocation >= center.DailyQuota)
                    return ApiResponse<AppointmentDto>.ErrorResponse("Training center has reached maximum capacity for the day");

                // Check retake quota if applicable
                if (request.IsRetake)
                {
                    var retakePercentage = await _unitOfWork.SystemConfigurations.GetIntConfigAsync("MaxRetakePercentage", 10);
                    var maxRetakes = (center.DailyQuota * retakePercentage) / 100;
                    var currentRetakes = await GetCurrentRetakesCountAsync(center.Id, slot.SlotDate);

                    if (currentRetakes >= maxRetakes)
                        return ApiResponse<AppointmentDto>.ErrorResponse("Retake quota for the day has been reached");
                }

                // Generate appointment number
                var appointmentNumber = GenerateAppointmentNumber();

                // Create appointment
                var appointment = new Appointment
                {
                    Id = Guid.NewGuid(),
                    AppointmentNumber = appointmentNumber,
                    UserId = userId,
                    TrainingCenterId = slot.TrainingCenterId,
                    SlotId = slot.Id,
                    AppointmentDate = slot.SlotDate,
                    AppointmentTime = slot.StartTime,
                    StatusId = (int)Enums.AppointmentStatus.Pending,
                    PaymentStatusId = (int)Enums.PaymentStatus.Pending,
                    Amount = await GetAppointmentFeeAsync(request.IsRetake),
                    OEPId = request.OEPId,
                    IsRetake = request.IsRetake,
                    Priority = request.IsRetake ? 2 : 1,
                    CreatedAt = DateTime.UtcNow,
                    HoldExpiry = DateTime.UtcNow.AddMinutes(20)
                };

                // Increment center allocation
                await _unitOfWork.TrainingCenters.IncrementAllocationAsync(slot.TrainingCenterId);

                // Increment slot booked count
                await _unitOfWork.AppointmentSlots.IncrementBookedCountAsync(slot.Id);

                await _unitOfWork.Appointments.AddAsync(appointment);
                await _unitOfWork.CompleteAsync();

                // Send notification
                await _notificationService.SendAppointmentConfirmationAsync(
                    user.PhoneNumber,
                    appointmentNumber,
                    appointment.AppointmentDate,
                    appointment.AppointmentTime);

                // Log audit
                await _auditService.LogActionAsync(
                    userId,
                    "Appointment Created",
                    "Appointment",
                    appointment.Id,
                    null,
                    $"Appointment {appointmentNumber} created for {appointment.AppointmentDate:yyyy-MM-dd} {appointment.AppointmentTime}");

                var appointmentDto = MapToAppointmentDto(appointment, user, center);
                return ApiResponse<AppointmentDto>.SuccessResponse(appointmentDto, "Appointment created successfully. Please complete payment within 20 minutes.");
            }
            catch (Exception ex)
            {
                return ApiResponse<AppointmentDto>.ErrorResponse($"Failed to create appointment: {ex.Message}");
            }
        }

        public async Task<ApiResponse<AppointmentDto>> GetAppointmentByIdAsync(Guid appointmentId)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<AppointmentDto>.ErrorResponse("Appointment not found");

                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(appointment.TrainingCenterId);

                var appointmentDto = MapToAppointmentDto(appointment, user, center);
                return ApiResponse<AppointmentDto>.SuccessResponse(appointmentDto, "Appointment retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<AppointmentDto>.ErrorResponse($"Failed to get appointment: {ex.Message}");
            }
        }

        public async Task<ApiResponse<List<AppointmentDto>>> GetUserAppointmentsAsync(Guid userId)
        {
            try
            {
                var appointments = await _unitOfWork.Appointments.GetUserAppointmentsAsync(userId);
                var appointmentDtos = new List<AppointmentDto>();

                foreach (var appointment in appointments)
                {
                    var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                    var center = await _unitOfWork.TrainingCenters.GetByIdAsync(appointment.TrainingCenterId);
                    appointmentDtos.Add(MapToAppointmentDto(appointment, user, center));
                }

                return ApiResponse<List<AppointmentDto>>.SuccessResponse(appointmentDtos, "Appointments retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<List<AppointmentDto>>.ErrorResponse($"Failed to get appointments: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<AvailableSlotDto>>> GetAvailableSlotsAsync(SlotAvailabilityRequest request)
        {
            try
            {
                var availableDates = await _unitOfWork.AppointmentSlots.GetAvailableDatesAsync(
                    request.City, request.StartDate, request.EndDate);

                var availableSlots = new List<AvailableSlotDto>();

                foreach (var date in availableDates)
                {
                    var slots = await _unitOfWork.AppointmentSlots.GetAvailableSlotsAsync(request.City, date);

                    var slotGroups = slots.GroupBy(s => new { s.StartTime, s.EndTime })
                        .Select(g => new AvailableSlotDto
                        {
                            SlotDate = date,
                            StartTime = g.Key.StartTime,
                            EndTime = g.Key.EndTime,
                            AvailableSlots = g.Sum(s => s.MaxCapacity - s.BookedCount),
                            IsFullyBooked = g.All(s => s.BookedCount >= s.MaxCapacity)
                        })
                        .Where(s => s.AvailableSlots > 0 && !s.IsFullyBooked);

                    availableSlots.AddRange(slotGroups);
                }

                return ApiResponse<IEnumerable<AvailableSlotDto>>.SuccessResponse(availableSlots, "Available slots retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<AvailableSlotDto>>.ErrorResponse($"Failed to get available slots: {ex.Message}");
            }
        }

        public async Task<ApiResponse<AppointmentDto>> CancelAppointmentAsync(Guid appointmentId, Guid userId)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<AppointmentDto>.ErrorResponse("Appointment not found");

                // Check permissions
                var user = await _unitOfWork.Users.GetByIdAsync(userId);
                if (appointment.UserId != userId && user.RoleId != (int)Enums.UserRole.SuperAdmin)
                    return ApiResponse<AppointmentDto>.ErrorResponse("You are not authorized to cancel this appointment");

                // Check if appointment can be cancelled
                if (appointment.StatusId == (int)Enums.AppointmentStatus.Completed ||
                    appointment.StatusId == (int)Enums.AppointmentStatus.Cancelled ||
                    appointment.StatusId == (int)Enums.AppointmentStatus.Missed)
                    return ApiResponse<AppointmentDto>.ErrorResponse("Appointment cannot be cancelled");

                // Update appointment status
                appointment.StatusId = (int)Enums.AppointmentStatus.Cancelled;
                appointment.PaymentStatusId = (int)Enums.PaymentStatus.Refunded;
                appointment.CancelledAt = DateTime.UtcNow;
                appointment.CancelledBy = userId;
                appointment.UpdatedAt = DateTime.UtcNow;

                // Decrement center allocation
                await _unitOfWork.TrainingCenters.DecrementAllocationAsync(appointment.TrainingCenterId);

                // Decrement slot booked count
                await _unitOfWork.AppointmentSlots.DecrementBookedCountAsync(appointment.SlotId);

                await _unitOfWork.Appointments.UpdateAsync(appointment);
                await _unitOfWork.CompleteAsync();

                // Send notification
                var appointmentUser = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                await _notificationService.SendSMSAsync(
                    appointmentUser.PhoneNumber,
                    $"Your appointment #{appointment.AppointmentNumber} has been cancelled. Slot has been released.");

                // Log audit
                await _auditService.LogActionAsync(
                    userId,
                    "Appointment Cancelled",
                    "Appointment",
                    appointment.Id,
                    $"Status: {((Enums.AppointmentStatus)appointment.StatusId).ToString()}",
                    $"Status: {Enums.AppointmentStatus.Cancelled}");

                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(appointment.TrainingCenterId);
                var appointmentDto = MapToAppointmentDto(appointment, appointmentUser, center);
                return ApiResponse<AppointmentDto>.SuccessResponse(appointmentDto, "Appointment cancelled successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<AppointmentDto>.ErrorResponse($"Failed to cancel appointment: {ex.Message}");
            }
        }

        public async Task<ApiResponse<AppointmentDto>> ConfirmPaymentAsync(Core.DTOs.PaymentRequest request)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(request.AppointmentId);
                if (appointment == null)
                    return ApiResponse<AppointmentDto>.ErrorResponse("Appointment not found");

                // Check if payment is already confirmed
                if (appointment.PaymentStatusId == (int)Enums.PaymentStatus.Paid)
                    return ApiResponse<AppointmentDto>.ErrorResponse("Payment already confirmed");

                // Check if hold expired
                if (appointment.HoldExpiry < DateTime.UtcNow)
                {
                    // Auto-cancel expired appointment
                    appointment.StatusId = (int)Enums.AppointmentStatus.Cancelled;
                    appointment.UpdatedAt = DateTime.UtcNow;
                    await _unitOfWork.Appointments.UpdateAsync(appointment);
                    return ApiResponse<AppointmentDto>.ErrorResponse("Appointment hold expired. Please book a new appointment.");
                }

                // Process payment using injected service
                var paymentResponse = await _paymentService.ProcessPaymentAsync(new Core.DTOs.PaymentRequest
                {
                    AppointmentId = appointment.Id,
                    AppointmentNumber = appointment.AppointmentNumber,
                    Amount = request.Amount,
                    PaymentMethod = request.PaymentMethod,
                    TransactionId = request.TransactionId
                });

                if (!paymentResponse.Success)
                    return ApiResponse<AppointmentDto>.ErrorResponse($"Payment failed: {paymentResponse.Message}");

                // Update appointment
                appointment.PaymentStatusId = (int)Enums.PaymentStatus.Paid;
                appointment.StatusId = (int)Enums.AppointmentStatus.Confirmed;
                appointment.TransactionId = paymentResponse.Data.TransactionId;
                appointment.PaymentMethod = paymentResponse.Data.PaymentMethod;
                appointment.PaymentDate = DateTime.UtcNow;
                appointment.Amount = paymentResponse.Data.Amount;
                appointment.UpdatedAt = DateTime.UtcNow;

                await _unitOfWork.Appointments.UpdateAsync(appointment);
                await _unitOfWork.CompleteAsync();

                // Send notifications
                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(appointment.TrainingCenterId);

                await _notificationService.SendPaymentConfirmationAsync(
                    user.PhoneNumber,
                    appointment.AppointmentNumber,
                    appointment.Amount.Value);

                // Log audit
                await _auditService.LogActionAsync(
                    user.Id,
                    "Payment Confirmed",
                    "Appointment",
                    appointment.Id,
                    $"PaymentStatus: {Enums.PaymentStatus.Pending}",
                    $"PaymentStatus: {Enums.PaymentStatus.Paid}, TransactionId: {paymentResponse.Data.TransactionId}");

                var appointmentDto = MapToAppointmentDto(appointment, user, center);
                return ApiResponse<AppointmentDto>.SuccessResponse(appointmentDto, "Payment confirmed successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<AppointmentDto>.ErrorResponse($"Failed to confirm payment: {ex.Message}");
            }
        }

        public async Task<ApiResponse<AppointmentDto>> RescheduleAppointmentAsync(RescheduleAppointmentRequest request, Guid adminId)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(request.AppointmentId);
                if (appointment == null)
                    return ApiResponse<AppointmentDto>.ErrorResponse("Appointment not found");

                // Only Super Admin can reschedule
                var admin = await _unitOfWork.Users.GetByIdAsync(adminId);
                if (admin.RoleId != (int)Enums.UserRole.SuperAdmin)
                    return ApiResponse<AppointmentDto>.ErrorResponse("Only Super Admin can reschedule appointments");

                // Find new slot
                var newSlot = await _unitOfWork.AppointmentSlots.GetNextAvailableSlotAsync(
                    (await _unitOfWork.TrainingCenters.GetByIdAsync(appointment.TrainingCenterId))?.City,
                    request.NewDate);

                if (newSlot == null || newSlot.StartTime != request.NewTime)
                    return ApiResponse<AppointmentDto>.ErrorResponse("Requested slot is not available");

                // Decrement old slot and center
                await _unitOfWork.AppointmentSlots.DecrementBookedCountAsync(appointment.SlotId);
                await _unitOfWork.TrainingCenters.DecrementAllocationAsync(appointment.TrainingCenterId);

                // Update appointment
                var oldDate = appointment.AppointmentDate;
                var oldTime = appointment.AppointmentTime;
                var oldCenterId = appointment.TrainingCenterId;

                appointment.TrainingCenterId = newSlot.TrainingCenterId;
                appointment.SlotId = newSlot.Id;
                appointment.AppointmentDate = newSlot.SlotDate;
                appointment.AppointmentTime = newSlot.StartTime;
                appointment.UpdatedAt = DateTime.UtcNow;

                // Increment new slot and center
                await _unitOfWork.AppointmentSlots.IncrementBookedCountAsync(newSlot.Id);
                await _unitOfWork.TrainingCenters.IncrementAllocationAsync(newSlot.TrainingCenterId);

                await _unitOfWork.Appointments.UpdateAsync(appointment);
                await _unitOfWork.CompleteAsync();

                // Send notification
                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                await _notificationService.SendSMSAsync(
                    user.PhoneNumber,
                    $"Your appointment #{appointment.AppointmentNumber} has been rescheduled to {appointment.AppointmentDate:dd-MMM-yyyy} at {appointment.AppointmentTime:hh\\:mm tt}");

                // Log audit
                await _auditService.LogActionAsync(
                    adminId,
                    "Appointment Rescheduled",
                    "Appointment",
                    appointment.Id,
                    $"Date: {oldDate:yyyy-MM-dd}, Time: {oldTime}, Center: {oldCenterId}",
                    $"Date: {appointment.AppointmentDate:yyyy-MM-dd}, Time: {appointment.AppointmentTime}, Center: {appointment.TrainingCenterId}, Reason: {request.Reason}");

                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(appointment.TrainingCenterId);
                var appointmentDto = MapToAppointmentDto(appointment, user, center);
                return ApiResponse<AppointmentDto>.SuccessResponse(appointmentDto, "Appointment rescheduled successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<AppointmentDto>.ErrorResponse($"Failed to reschedule appointment: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> ReleaseExpiredSlotsAsync()
        {
            try
            {
                var expiredAppointments = await _unitOfWork.Appointments.GetExpiredPendingAppointmentsAsync();
                int releasedCount = 0;

                foreach (var appointment in expiredAppointments)
                {
                    appointment.StatusId = (int)Enums.AppointmentStatus.Cancelled;
                    appointment.UpdatedAt = DateTime.UtcNow;

                    // Decrement counts
                    await _unitOfWork.TrainingCenters.DecrementAllocationAsync(appointment.TrainingCenterId);
                    await _unitOfWork.AppointmentSlots.DecrementBookedCountAsync(appointment.SlotId);

                    releasedCount++;
                }

                if (releasedCount > 0)
                {
                    await _unitOfWork.CompleteAsync();
                    await _auditService.LogActionAsync(
                        null,
                        "Expired Slots Released",
                        "System",
                        null,
                        null,
                        $"Released {releasedCount} expired appointment slots");
                }

                return ApiResponse<bool>.SuccessResponse(true, $"Released {releasedCount} expired slots");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to release expired slots: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<AppointmentDto>>> GetCenterAppointmentsAsync(Guid centerId, DateTime date)
        {
            try
            {
                var appointments = await _unitOfWork.Appointments.GetCenterAppointmentsAsync(centerId, date);
                var appointmentDtos = new List<AppointmentDto>();

                foreach (var appointment in appointments)
                {
                    var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                    var center = await _unitOfWork.TrainingCenters.GetByIdAsync(appointment.TrainingCenterId);
                    appointmentDtos.Add(MapToAppointmentDto(appointment, user, center));
                }

                return ApiResponse<IEnumerable<AppointmentDto>>.SuccessResponse(appointmentDtos, "Center appointments retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<AppointmentDto>>.ErrorResponse($"Failed to get center appointments: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> MarkAttendanceAsync(Guid appointmentId, bool isPresent)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<bool>.ErrorResponse("Appointment not found");

                if (appointment.StatusId != (int)Enums.AppointmentStatus.Confirmed)
                    return ApiResponse<bool>.ErrorResponse("Appointment is not confirmed");

                appointment.StatusId = isPresent ?
                    (int)Enums.AppointmentStatus.Completed :
                    (int)Enums.AppointmentStatus.NoShow;
                appointment.UpdatedAt = DateTime.UtcNow;

                await _unitOfWork.Appointments.UpdateAsync(appointment);
                await _unitOfWork.CompleteAsync();

                // Log audit
                var status = isPresent ? "Present" : "Absent";
                await _auditService.LogActionAsync(
                    null,
                    "Attendance Marked",
                    "Appointment",
                    appointment.Id,
                    null,
                    $"Marked as {status}");

                return ApiResponse<bool>.SuccessResponse(true, $"Attendance marked as {(isPresent ? "Present" : "Absent")}");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to mark attendance: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> MarkAsNoShowAsync(Guid appointmentId)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<bool>.ErrorResponse("Appointment not found");

                if (appointment.AppointmentDate.Date > DateTime.Today)
                    return ApiResponse<bool>.ErrorResponse("Cannot mark future appointments as no-show");

                appointment.StatusId = (int)Enums.AppointmentStatus.Missed;
                appointment.UpdatedAt = DateTime.UtcNow;

                await _unitOfWork.Appointments.UpdateAsync(appointment);
                await _unitOfWork.CompleteAsync();

                // Log audit
                await _auditService.LogActionAsync(
                    null,
                    "Marked as No-Show",
                    "Appointment",
                    appointment.Id,
                    $"Status: {((Enums.AppointmentStatus)appointment.StatusId).ToString()}",
                    $"Status: {Enums.AppointmentStatus.Missed}");

                return ApiResponse<bool>.SuccessResponse(true, "Appointment marked as no-show");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to mark as no-show: {ex.Message}");
            }
        }

        public async Task<ApiResponse<AppointmentDto>> GetAppointmentByCNICAsync(string cnic)
        {
            try
            {
                var user = await _unitOfWork.Users.GetByCNICAsync(cnic);
                if (user == null)
                    return ApiResponse<AppointmentDto>.ErrorResponse("User not found");

                var appointment = await _unitOfWork.Appointments.GetActiveAppointmentByUserIdAsync(user.Id);
                if (appointment == null)
                    return ApiResponse<AppointmentDto>.ErrorResponse("No active appointment found");

                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(appointment.TrainingCenterId);
                var appointmentDto = MapToAppointmentDto(appointment, user, center);

                return ApiResponse<AppointmentDto>.SuccessResponse(appointmentDto, "Appointment retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<AppointmentDto>.ErrorResponse($"Failed to get appointment: {ex.Message}");
            }
        }
        // Implementation in AppointmentService.cs
        public async Task<ApiResponse<IEnumerable<AppointmentDto>>> GetAppointmentsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            try
            {
                var appointments = await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate);
                var appointmentDtos = new List<AppointmentDto>();

                foreach (var appointment in appointments)
                {
                    var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                    var center = await _unitOfWork.TrainingCenters.GetByIdAsync(appointment.TrainingCenterId);

                    appointmentDtos.Add(new AppointmentDto
                    {
                        Id = appointment.Id,
                        AppointmentNumber = appointment.AppointmentNumber,
                        UserName = user?.FullName,
                        UserCNIC = user?.CNIC,
                        TrainingCenterName = center?.CenterName,
                        TrainingCenterCity = center?.City,
                        AppointmentDate = appointment.AppointmentDate,
                        AppointmentTime = appointment.AppointmentTime,
                        Status = ((Enums.AppointmentStatus)appointment.StatusId).ToString(),
                        PaymentStatus = ((Enums.PaymentStatus)appointment.PaymentStatusId).ToString(),
                        Amount = appointment.Amount,
                        IsRetake = appointment.IsRetake,
                        CreatedAt = appointment.CreatedAt,
                        HoldExpiry = appointment.HoldExpiry
                    });
                }

                return ApiResponse<IEnumerable<AppointmentDto>>.SuccessResponse(appointmentDtos, "Appointments retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<AppointmentDto>>.ErrorResponse($"Failed to get appointments: {ex.Message}");
            }
        }
        public async Task<ApiResponse<bool>> CheckSlotAvailabilityAsync(SlotAvailabilityRequest request)
        {
            try
            {
                var availableSlots = await GetAvailableSlotsAsync(request);
                if (!availableSlots.Success || !availableSlots.Data.Any())
                    return ApiResponse<bool>.ErrorResponse("No slots available for the selected criteria");

                return ApiResponse<bool>.SuccessResponse(true, "Slots are available");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to check slot availability: {ex.Message}");
            }
        }

        private async Task<int> GetCurrentRetakesCountAsync(Guid centerId, DateTime date)
        {
            var appointments = await _unitOfWork.Appointments.FindAsync(a =>
                a.TrainingCenterId == centerId &&
                a.AppointmentDate == date &&
                a.IsRetake);

            return appointments.Count();
        }

        private async Task<decimal> GetAppointmentFeeAsync(bool isRetake)
        {
            var baseFee = await _unitOfWork.SystemConfigurations.GetDecimalConfigAsync("AppointmentFee", 1000);
            var retakeFee = await _unitOfWork.SystemConfigurations.GetDecimalConfigAsync("RetakeFee", 500);

            return isRetake ? retakeFee : baseFee;
        }

        private string GenerateAppointmentNumber()
        {
            return $"APT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}";
        }

        private AppointmentDto MapToAppointmentDto(Appointment appointment, User user, TrainingCenter center)
        {
            return new AppointmentDto
            {
                Id = appointment.Id,
                AppointmentNumber = appointment.AppointmentNumber,
                UserName = user?.FullName,
                UserCNIC = user?.CNIC,
                TrainingCenterName = center?.CenterName,
                TrainingCenterCity = center?.City,
                AppointmentDate = appointment.AppointmentDate,
                AppointmentTime = appointment.AppointmentTime,
                Status = ((Enums.AppointmentStatus)appointment.StatusId).ToString(),
                PaymentStatus = ((Enums.PaymentStatus)appointment.PaymentStatusId).ToString(),
                Amount = appointment.Amount,
                IsRetake = appointment.IsRetake,
                CreatedAt = appointment.CreatedAt,
                HoldExpiry = appointment.HoldExpiry
            };
        }
    }
}