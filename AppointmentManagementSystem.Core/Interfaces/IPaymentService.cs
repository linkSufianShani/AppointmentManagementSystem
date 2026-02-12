// AppointmentManagementSystem.Core/Interfaces/IPaymentService.cs
using AppointmentManagementSystem.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface IPaymentService
    {
        Task<ApiResponse<PaymentResponse>> ProcessPaymentAsync(Core.DTOs.PaymentRequest request);
        Task<ApiResponse<bool>> VerifyPaymentAsync(string transactionId);
        Task<ApiResponse<PaymentStatusDto>> GetPaymentStatusAsync(Guid appointmentId);
        Task<ApiResponse<bool>> RefundPaymentAsync(Guid appointmentId, string reason);
        Task<ApiResponse<IEnumerable<PaymentHistoryDto>>> GetPaymentHistoryAsync(Guid userId);
    }

    public class PaymentResponse
    {
        public bool Success { get; set; }
        public string TransactionId { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public string Message { get; set; }
    }

    public class PaymentStatusDto
    {
        public string Status { get; set; }
        public int Count { get; set; }
        public decimal TotalAmount { get; set; }
        public string TransactionId { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public DateTime? PaymentDate { get; set; }
    }

    public class PaymentHistoryDto
    {
        public DateTime PaymentDate { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public string TransactionId { get; set; }
        public string Status { get; set; }
        public string AppointmentNumber { get; set; }
    }
}