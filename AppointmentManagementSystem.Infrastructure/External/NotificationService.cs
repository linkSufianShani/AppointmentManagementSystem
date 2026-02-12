// AppointmentManagementSystem.Core/Services/NotificationService.cs
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<NotificationService> _logger;
        private readonly ISMSService _smsService;
        private readonly IEmailService _emailService;

        public NotificationService(
            IConfiguration configuration,
            ILogger<NotificationService> logger,
            ISMSService smsService,
            IEmailService emailService)
        {
            _configuration = configuration;
            _logger = logger;
            _smsService = smsService;
            _emailService = emailService;
        }

        public async Task<bool> SendSMSAsync(string phoneNumber, string message)
        {
            try
            {
                _logger.LogInformation($"Sending SMS to {phoneNumber}: {message}");
                // Use SMS service or implement SMS sending logic here
                // For now, we'll assume success
                await Task.Delay(100); // Simulate sending delay
                _logger.LogInformation($"SMS sent successfully to {phoneNumber}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send SMS to {phoneNumber}");
                return false;
            }
        }

        public async Task<bool> SendEmailAsync(string email, string subject, string body, bool isHtml = true)
        {
            try
            {
                _logger.LogInformation($"Sending email to {email}: {subject}");
                // Use email service
                await _emailService.SendEmailAsync(email, subject, body, isHtml);
                _logger.LogInformation($"Email sent successfully to {email}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send email to {email}");
                return false;
            }
        }

        public async Task<bool> SendOTPAsync(string phoneNumber, string otp)
        {
            try
            {
                string message = $"Your OTP for Appointment Management System is: {otp}. Valid for 5 minutes.";
                return await SendSMSAsync(phoneNumber, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send OTP to {phoneNumber}");
                return false;
            }
        }

        public async Task<bool> SendAppointmentConfirmationAsync(string phoneNumber, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime)
        {
            try
            {
                string message = $"Appointment #{appointmentNumber} confirmed for {appointmentDate:dd MMM yyyy} at {appointmentTime:hh\\:mm}. Please arrive 15 minutes early.";
                return await SendSMSAsync(phoneNumber, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send appointment confirmation to {phoneNumber}");
                return false;
            }
        }

        public async Task<bool> SendPaymentConfirmationAsync(string phoneNumber, string appointmentNumber, decimal amount)
        {
            try
            {
                string message = $"Payment of PKR {amount:N0} for appointment #{appointmentNumber} confirmed. Receipt will be emailed.";
                return await SendSMSAsync(phoneNumber, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send payment confirmation to {phoneNumber}");
                return false;
            }
        }

        public async Task<bool> SendReminderAsync(string phoneNumber, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime)
        {
            try
            {
                string message = $"Reminder: Appointment #{appointmentNumber} is scheduled for {appointmentDate:dd MMM yyyy} at {appointmentTime:hh\\:mm}. Please bring your CNIC.";
                return await SendSMSAsync(phoneNumber, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send reminder to {phoneNumber}");
                return false;
            }
        }

        public async Task<bool> SendTrainingCompletionAsync(string phoneNumber, string certificateNumber)
        {
            try
            {
                string message = $"Congratulations! Your training is complete. Certificate #{certificateNumber} has been issued. Check your email for details.";
                return await SendSMSAsync(phoneNumber, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send training completion to {phoneNumber}");
                return false;
            }
        }

        public async Task<bool> SendBulkSMSAsync(List<string> phoneNumbers, string message)
        {
            try
            {
                _logger.LogInformation($"Sending bulk SMS to {phoneNumbers.Count} numbers");
                bool allSuccess = true;

                foreach (var phoneNumber in phoneNumbers)
                {
                    var success = await SendSMSAsync(phoneNumber, message);
                    if (!success) allSuccess = false;
                }

                return allSuccess;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send bulk SMS");
                return false;
            }
        }

        public async Task<bool> SendAppointmentConfirmationEmailAsync(string toEmail, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime, string centerName, string centerAddress)
        {
            try
            {
                string subject = $"Appointment #{appointmentNumber} Confirmation";
                string body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 5px; }}
        .header {{ background-color: #007bff; color: white; padding: 15px; text-align: center; border-radius: 5px 5px 0 0; }}
        .content {{ padding: 20px; }}
        .appointment-details {{ background-color: #f8f9fa; padding: 15px; border-radius: 5px; margin: 15px 0; }}
        .footer {{ text-align: center; padding: 15px; color: #666; font-size: 12px; border-top: 1px solid #ddd; margin-top: 20px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h2>Appointment Confirmation</h2>
        </div>
        <div class='content'>
            <p>Dear Applicant,</p>
            <p>Your appointment has been successfully scheduled.</p>
            
            <div class='appointment-details'>
                <h3>Appointment Details:</h3>
                <p><strong>Appointment #:</strong> {appointmentNumber}</p>
                <p><strong>Date:</strong> {appointmentDate:dd MMMM yyyy}</p>
                <p><strong>Time:</strong> {appointmentTime:hh\\:mm}</p>
                <p><strong>Center:</strong> {centerName}</p>
                <p><strong>Address:</strong> {centerAddress}</p>
            </div>
            
            <p><strong>Important Instructions:</strong></p>
            <ul>
                <li>Please arrive 15 minutes before your scheduled time</li>
                <li>Bring your original CNIC</li>
                <li>Carry a printout or screenshot of this confirmation</li>
                <li>Late arrivals may result in appointment cancellation</li>
            </ul>
            
            <p>Thank you for using our appointment system.</p>
        </div>
        <div class='footer'>
            <p>This is an automated email. Please do not reply.</p>
            <p>© {DateTime.Now.Year} Appointment Management System</p>
        </div>
    </div>
</body>
</html>";

                return await SendEmailAsync(toEmail, subject, body, true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send appointment confirmation email to {toEmail}");
                return false;
            }
        }

        public async Task<bool> SendPaymentConfirmationEmailAsync(string toEmail, string appointmentNumber, decimal amount, string paymentMethod, DateTime paymentDate)
        {
            try
            {
                string subject = $"Payment Confirmation - Appointment #{appointmentNumber}";
                string body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 5px; }}
        .header {{ background-color: #28a745; color: white; padding: 15px; text-align: center; border-radius: 5px 5px 0 0; }}
        .content {{ padding: 20px; }}
        .payment-details {{ background-color: #f8f9fa; padding: 15px; border-radius: 5px; margin: 15px 0; }}
        .footer {{ text-align: center; padding: 15px; color: #666; font-size: 12px; border-top: 1px solid #ddd; margin-top: 20px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h2>Payment Confirmation</h2>
        </div>
        <div class='content'>
            <p>Dear Applicant,</p>
            <p>Your payment has been successfully processed.</p>
            
            <div class='payment-details'>
                <h3>Payment Details:</h3>
                <p><strong>Appointment #:</strong> {appointmentNumber}</p>
                <p><strong>Amount Paid:</strong> PKR {amount:N0}</p>
                <p><strong>Payment Method:</strong> {paymentMethod}</p>
                <p><strong>Transaction Date:</strong> {paymentDate:dd MMMM yyyy HH:mm}</p>
                <p><strong>Status:</strong> <span style='color: #28a745; font-weight: bold;'>Confirmed</span></p>
            </div>
            
            <p>Please keep this confirmation for your records. You can now proceed with your appointment.</p>
            
            <p>Thank you for your payment.</p>
        </div>
        <div class='footer'>
            <p>This is an automated email. Please do not reply.</p>
            <p>© {DateTime.Now.Year} Appointment Management System</p>
        </div>
    </div>
</body>
</html>";

                return await SendEmailAsync(toEmail, subject, body, true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send payment confirmation email to {toEmail}");
                return false;
            }
        }

        public async Task<bool> SendCertificateEmailAsync(string toEmail, string certificateNumber, string userName, DateTime issueDate, string downloadLink)
        {
            try
            {
                string subject = $"Training Certificate #{certificateNumber}";
                string body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 5px; }}
        .header {{ background-color: #ffc107; color: #333; padding: 15px; text-align: center; border-radius: 5px 5px 0 0; }}
        .content {{ padding: 20px; }}
        .certificate-details {{ background-color: #fff8e1; padding: 15px; border-radius: 5px; margin: 15px 0; border-left: 4px solid #ffc107; }}
        .footer {{ text-align: center; padding: 15px; color: #666; font-size: 12px; border-top: 1px solid #ddd; margin-top: 20px; }}
        .btn {{ display: inline-block; padding: 10px 20px; background-color: #007bff; color: white; text-decoration: none; border-radius: 5px; margin: 15px 0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h2>Certificate of Completion</h2>
        </div>
        <div class='content'>
            <p>Dear {userName},</p>
            <p>Congratulations on successfully completing your training!</p>
            
            <div class='certificate-details'>
                <h3>Certificate Details:</h3>
                <p><strong>Certificate #:</strong> {certificateNumber}</p>
                <p><strong>Name:</strong> {userName}</p>
                <p><strong>Issue Date:</strong> {issueDate:dd MMMM yyyy}</p>
                <p><strong>Status:</strong> <span style='color: #28a745; font-weight: bold;'>Verified</span></p>
            </div>
            
            <p>You can download your certificate using the link below:</p>
            <a href='{downloadLink}' class='btn'>Download Certificate</a>
            
            <p><strong>Note:</strong> This certificate is valid for verification purposes. Keep it safe for future reference.</p>
            
            <p>Best regards,<br>Training Department</p>
        </div>
        <div class='footer'>
            <p>This is an automated email. Please do not reply.</p>
            <p>© {DateTime.Now.Year} Appointment Management System</p>
        </div>
    </div>
</body>
</html>";

                return await SendEmailAsync(toEmail, subject, body, true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send certificate email to {toEmail}");
                return false;
            }
        }

        public async Task<bool> SendReminderEmailAsync(string toEmail, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime, string centerName)
        {
            try
            {
                string subject = $"Reminder: Appointment #{appointmentNumber} Tomorrow";
                string body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 5px; }}
        .header {{ background-color: #17a2b8; color: white; padding: 15px; text-align: center; border-radius: 5px 5px 0 0; }}
        .content {{ padding: 20px; }}
        .reminder-details {{ background-color: #e7f3fe; padding: 15px; border-radius: 5px; margin: 15px 0; border-left: 4px solid #17a2b8; }}
        .footer {{ text-align: center; padding: 15px; color: #666; font-size: 12px; border-top: 1px solid #ddd; margin-top: 20px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h2>Appointment Reminder</h2>
        </div>
        <div class='content'>
            <p>Dear Applicant,</p>
            <p>This is a reminder about your scheduled appointment.</p>
            
            <div class='reminder-details'>
                <h3>Appointment Details:</h3>
                <p><strong>Appointment #:</strong> {appointmentNumber}</p>
                <p><strong>Date:</strong> {appointmentDate:dd MMMM yyyy} (Tomorrow)</p>
                <p><strong>Time:</strong> {appointmentTime:hh\\:mm}</p>
                <p><strong>Center:</strong> {centerName}</p>
            </div>
            
            <p><strong>Important Reminders:</strong></p>
            <ul>
                <li>Please arrive 15 minutes before your scheduled time</li>
                <li>Bring your original CNIC (mandatory)</li>
                <li>Carry a printout or screenshot of this confirmation</li>
                <li>Late arrivals may result in appointment cancellation</li>
                <li>Parking may be limited, plan accordingly</li>
            </ul>
            
            <p>If you need to reschedule or cancel, please do so through the appointment portal.</p>
        </div>
        <div class='footer'>
            <p>This is an automated reminder. Please do not reply.</p>
            <p>© {DateTime.Now.Year} Appointment Management System</p>
        </div>
    </div>
</body>
</html>";

                return await SendEmailAsync(toEmail, subject, body, true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send reminder email to {toEmail}");
                return false;
            }
        }

        public async Task<bool> SendAssessmentResultEmailAsync(string toEmail, string userName, bool passed, decimal score, int totalQuestions, int correctAnswers)
        {
            try
            {
                string status = passed ? "Passed" : "Not Passed";
                string statusColor = passed ? "#28a745" : "#dc3545";
                string subject = $"Assessment Result - {status}";

                string body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 5px; }}
        .header {{ background-color: {statusColor}; color: white; padding: 15px; text-align: center; border-radius: 5px 5px 0 0; }}
        .content {{ padding: 20px; }}
        .result-details {{ background-color: #f8f9fa; padding: 15px; border-radius: 5px; margin: 15px 0; }}
        .footer {{ text-align: center; padding: 15px; color: #666; font-size: 12px; border-top: 1px solid #ddd; margin-top: 20px; }}
        .score {{ font-size: 24px; font-weight: bold; text-align: center; margin: 20px 0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h2>Assessment Result</h2>
        </div>
        <div class='content'>
            <p>Dear {userName},</p>
            
            <div class='result-details'>
                <h3 style='text-align: center; color: {statusColor};'>{status}</h3>
                <div class='score' style='color: {statusColor};'>{score}%</div>
                
                <h4>Performance Summary:</h4>
                <p><strong>Total Questions:</strong> {totalQuestions}</p>
                <p><strong>Correct Answers:</strong> {correctAnswers}</p>
                <p><strong>Score:</strong> {score}%</p>
                <p><strong>Passing Score:</strong> 70%</p>
                <p><strong>Result:</strong> <span style='color: {statusColor}; font-weight: bold;'>{status}</span></p>
            </div>
            
            {(passed ?
                "<p>Congratulations! You have successfully passed the assessment. Your certificate will be issued shortly.</p>" :
                "<p>You did not meet the passing criteria. You may retake the assessment after 7 days.</p>")}
            
            <p>Thank you for completing the assessment.</p>
        </div>
        <div class='footer'>
            <p>This is an automated email. Please do not reply.</p>
            <p>© {DateTime.Now.Year} Appointment Management System</p>
        </div>
    </div>
</body>
</html>";

                return await SendEmailAsync(toEmail, subject, body, true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to send assessment result email to {toEmail}");
                return false;
            }
        }
    }
}