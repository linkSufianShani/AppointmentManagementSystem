// AppointmentManagementSystem.Core/Interfaces/INotificationService.cs
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface INotificationService
    {
        Task<bool> SendSMSAsync(string phoneNumber, string message);
        Task<bool> SendEmailAsync(string email, string subject, string body, bool isHtml = true);
        Task<bool> SendOTPAsync(string phoneNumber, string otp);
        Task<bool> SendAppointmentConfirmationAsync(string phoneNumber, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime);
        Task<bool> SendPaymentConfirmationAsync(string phoneNumber, string appointmentNumber, decimal amount);
        Task<bool> SendReminderAsync(string phoneNumber, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime);
        Task<bool> SendTrainingCompletionAsync(string phoneNumber, string certificateNumber);
        Task<bool> SendBulkSMSAsync(List<string> phoneNumbers, string message);
        Task<bool> SendAppointmentConfirmationEmailAsync(string toEmail, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime, string centerName, string centerAddress);
        Task<bool> SendPaymentConfirmationEmailAsync(string toEmail, string appointmentNumber, decimal amount, string paymentMethod, DateTime paymentDate);
        Task<bool> SendCertificateEmailAsync(string toEmail, string certificateNumber, string userName, DateTime issueDate, string downloadLink);
        Task<bool> SendReminderEmailAsync(string toEmail, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime, string centerName);
        Task<bool> SendAssessmentResultEmailAsync(string toEmail, string userName, bool passed, decimal score, int totalQuestions, int correctAnswers);
    }
}