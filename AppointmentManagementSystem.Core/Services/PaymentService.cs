// AppointmentManagementSystem.Core/Services/PaymentService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;
        private readonly IPaymentGatewayService _paymentGatewayService;

        public PaymentService(
            IUnitOfWork unitOfWork,
            IAuditService auditService,
            IPaymentGatewayService paymentGatewayService)
        {
            _unitOfWork = unitOfWork;
            _auditService = auditService;
            _paymentGatewayService = paymentGatewayService;
        }

        public async Task<ApiResponse<PaymentResponse>> ProcessPaymentAsync(Core.DTOs.PaymentRequest request)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByAppointmentNumberAsync(request.AppointmentNumber);
                if (appointment == null)
                    return ApiResponse<PaymentResponse>.ErrorResponse("Appointment not found");

                // Check if payment is already completed
                if (appointment.PaymentStatusId == (int)Enums.PaymentStatus.Paid)
                    return ApiResponse<PaymentResponse>.ErrorResponse("Payment already completed for this appointment");

                // Check if hold expired
                if (appointment.HoldExpiry < DateTime.UtcNow)
                {
                    // Auto-cancel expired appointment
                    appointment.StatusId = (int)Enums.AppointmentStatus.Cancelled;
                    appointment.UpdatedAt = DateTime.UtcNow;
                    await _unitOfWork.Appointments.UpdateAsync(appointment);
                    return ApiResponse<PaymentResponse>.ErrorResponse("Appointment hold expired. Please book a new appointment.");
                }

                // Get user details
                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                if (user == null)
                    return ApiResponse<PaymentResponse>.ErrorResponse("User not found");

                // Prepare payment request for gateway
                var gatewayRequest = new PaymentRequest
                {
                    AppointmentNumber = appointment.AppointmentNumber,
                    Amount = request.Amount,
                    PaymentMethod = request.PaymentMethod,
                    CNIC = user.CNIC,
                    PhoneNumber = user.PhoneNumber,
                    Email = user.Email,
                    TransactionId = request.TransactionId
                };

                // Process payment through gateway
                var gatewayResponse = await _paymentGatewayService.ProcessPaymentAsync(gatewayRequest);
                if (!gatewayResponse.Success)
                    return ApiResponse<PaymentResponse>.ErrorResponse($"Payment failed: {gatewayResponse.Message}");

                // Update appointment with payment details
                appointment.PaymentStatusId = (int)Enums.PaymentStatus.Paid;
                appointment.StatusId = (int)Enums.AppointmentStatus.Confirmed;
                appointment.TransactionId = gatewayResponse.TransactionId;
                appointment.PaymentMethod = gatewayResponse.PaymentMethod;
                appointment.PaymentDate = DateTime.UtcNow;
                appointment.Amount = gatewayResponse.Amount;
                appointment.UpdatedAt = DateTime.UtcNow;

                await _unitOfWork.Appointments.UpdateAsync(appointment);
                await _unitOfWork.CompleteAsync();

                // Log audit
                await _auditService.LogActionAsync(
                    appointment.UserId,
                    "Payment Processed",
                    "Appointment",
                    appointment.Id,
                    $"PaymentStatus: {Enums.PaymentStatus.Pending}, Status: {Enums.AppointmentStatus.Pending}",
                    $"PaymentStatus: {Enums.PaymentStatus.Paid}, Status: {Enums.AppointmentStatus.Confirmed}, TransactionId: {gatewayResponse.TransactionId}");

                var paymentResponse = new PaymentResponse
                {
                    Success = true,
                    TransactionId = gatewayResponse.TransactionId,
                    Amount = gatewayResponse.Amount,
                    PaymentMethod = gatewayResponse.PaymentMethod,
                    Message = "Payment processed successfully"
                };

                return ApiResponse<PaymentResponse>.SuccessResponse(paymentResponse, "Payment processed successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<PaymentResponse>.ErrorResponse($"Payment processing failed: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> VerifyPaymentAsync(string transactionId)
        {
            try
            {
                // Find appointment by transaction ID
                var appointment = (await _unitOfWork.Appointments.FindAsync(a => a.TransactionId == transactionId))
                    .FirstOrDefault();

                if (appointment == null)
                    return ApiResponse<bool>.ErrorResponse("Transaction not found");

                // Verify with payment gateway
                var isVerified = await _paymentGatewayService.VerifyPaymentAsync(transactionId, appointment.PaymentMethod);

                if (isVerified && appointment.PaymentStatusId != (int)Enums.PaymentStatus.Paid)
                {
                    // Update payment status if verified
                    appointment.PaymentStatusId = (int)Enums.PaymentStatus.Paid;
                    appointment.UpdatedAt = DateTime.UtcNow;
                    await _unitOfWork.Appointments.UpdateAsync(appointment);
                    await _unitOfWork.CompleteAsync();

                    // Log audit
                    await _auditService.LogActionAsync(
                        null,
                        "Payment Verified",
                        "Appointment",
                        appointment.Id,
                        $"PaymentStatus: {((Enums.PaymentStatus)appointment.PaymentStatusId).ToString()}",
                        $"PaymentStatus: {Enums.PaymentStatus.Paid}");
                }

                return ApiResponse<bool>.SuccessResponse(isVerified, isVerified ? "Payment verified successfully" : "Payment verification failed");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Payment verification failed: {ex.Message}");
            }
        }

        public async Task<ApiResponse<PaymentStatusDto>> GetPaymentStatusAsync(Guid appointmentId)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<PaymentStatusDto>.ErrorResponse("Appointment not found");

                var paymentStatus = new PaymentStatusDto
                {
                    Status = ((Enums.PaymentStatus)appointment.PaymentStatusId).ToString(),
                    TransactionId = appointment.TransactionId,
                    Amount = appointment.Amount ?? 0,
                    PaymentMethod = appointment.PaymentMethod,
                    PaymentDate = appointment.PaymentDate
                };

                return ApiResponse<PaymentStatusDto>.SuccessResponse(paymentStatus, "Payment status retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<PaymentStatusDto>.ErrorResponse($"Failed to get payment status: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> RefundPaymentAsync(Guid appointmentId, string reason)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<bool>.ErrorResponse("Appointment not found");

                // Check if payment was made
                if (appointment.PaymentStatusId != (int)Enums.PaymentStatus.Paid)
                    return ApiResponse<bool>.ErrorResponse("No payment found to refund");

                // Check if appointment can be refunded
                if (appointment.StatusId == (int)Enums.AppointmentStatus.Completed ||
                    appointment.StatusId == (int)Enums.AppointmentStatus.Missed)
                    return ApiResponse<bool>.ErrorResponse("Cannot refund completed or missed appointments");

                // In a real implementation, you would call the payment gateway's refund API
                // For now, we'll just update the status
                appointment.PaymentStatusId = (int)Enums.PaymentStatus.Refunded;
                appointment.StatusId = (int)Enums.AppointmentStatus.Cancelled;
                appointment.UpdatedAt = DateTime.UtcNow;
                appointment.CancelledAt = DateTime.UtcNow;

                // Decrement center allocation
                await _unitOfWork.TrainingCenters.DecrementAllocationAsync(appointment.TrainingCenterId);

                // Decrement slot booked count
                await _unitOfWork.AppointmentSlots.DecrementBookedCountAsync(appointment.SlotId);

                await _unitOfWork.Appointments.UpdateAsync(appointment);
                await _unitOfWork.CompleteAsync();

                // Notify user
                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                if (user != null)
                {
                    // In a real app, send SMS/email about refund
                }

                // Log audit
                await _auditService.LogActionAsync(
                    null,
                    "Payment Refunded",
                    "Appointment",
                    appointment.Id,
                    $"PaymentStatus: {Enums.PaymentStatus.Paid}, Status: {((Enums.AppointmentStatus)appointment.StatusId).ToString()}",
                    $"PaymentStatus: {Enums.PaymentStatus.Refunded}, Status: {Enums.AppointmentStatus.Cancelled}, Reason: {reason}");

                return ApiResponse<bool>.SuccessResponse(true, "Payment refund initiated successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to refund payment: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<PaymentHistoryDto>>> GetPaymentHistoryAsync(Guid userId)
        {
            try
            {
                var appointments = await _unitOfWork.Appointments.GetUserAppointmentsAsync(userId);
                var paymentHistory = new List<PaymentHistoryDto>();

                foreach (var appointment in appointments.Where(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Paid))
                {
                    paymentHistory.Add(new PaymentHistoryDto
                    {
                        PaymentDate = appointment.PaymentDate ?? appointment.CreatedAt,
                        Amount = appointment.Amount ?? 0,
                        PaymentMethod = appointment.PaymentMethod,
                        TransactionId = appointment.TransactionId,
                        Status = ((Enums.PaymentStatus)appointment.PaymentStatusId).ToString(),
                        AppointmentNumber = appointment.AppointmentNumber
                    });
                }

                return ApiResponse<IEnumerable<PaymentHistoryDto>>.SuccessResponse(
                    paymentHistory.OrderByDescending(p => p.PaymentDate),
                    "Payment history retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<PaymentHistoryDto>>.ErrorResponse($"Failed to get payment history: {ex.Message}");
            }
        }
    }
}