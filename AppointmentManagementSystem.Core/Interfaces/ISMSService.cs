// AppointmentManagementSystem.Core/Interfaces/ISMSService.cs
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{

    public interface ISMSService
    {
        Task<bool> SendSMSAsync(string phoneNumber, string message);
        Task<bool> SendOTPAsync(string phoneNumber, string otp);
        Task<bool> SendAppointmentConfirmationAsync(string phoneNumber, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime);
        Task<bool> SendPaymentConfirmationAsync(string phoneNumber, string appointmentNumber, decimal amount);
        Task<bool> SendReminderAsync(string phoneNumber, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime);
        Task<bool> SendTrainingCompletionAsync(string phoneNumber, string certificateNumber);
        Task<bool> SendBulkSMSAsync(List<string> phoneNumbers, string message);
    }
}