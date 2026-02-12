// AppointmentManagementSystem.Core/Interfaces/IEmailService.cs
using System;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{

    public interface IEmailService
    {
        Task<bool> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true);
        Task<bool> SendAppointmentConfirmationEmailAsync(string toEmail, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime, string centerName, string centerAddress);
        Task<bool> SendPaymentConfirmationEmailAsync(string toEmail, string appointmentNumber, decimal amount, string paymentMethod, DateTime paymentDate);
        Task<bool> SendCertificateEmailAsync(string toEmail, string certificateNumber, string userName, DateTime issueDate, string downloadLink);
        Task<bool> SendReminderEmailAsync(string toEmail, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime, string centerName);
        Task<bool> SendAssessmentResultEmailAsync(string toEmail, string userName, bool passed, decimal score, int totalQuestions, int correctAnswers);
    }
}