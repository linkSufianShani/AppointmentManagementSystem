// AppointmentManagementSystem.Infrastructure/External/EmailService.cs
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.External
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true)
        {
            try
            {
                var smtpHost = _configuration["Email:SmtpHost"];
                var smtpPort = int.Parse(_configuration["Email:SmtpPort"]);
                var smtpUsername = _configuration["Email:SmtpUsername"];
                var smtpPassword = _configuration["Email:SmtpPassword"];
                var fromEmail = _configuration["Email:FromEmail"];
                var fromName = _configuration["Email:FromName"];

                using (var client = new SmtpClient(smtpHost, smtpPort))
                {
                    client.Credentials = new NetworkCredential(smtpUsername, smtpPassword);
                    client.EnableSsl = true;

                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(fromEmail, fromName),
                        Subject = subject,
                        Body = body,
                        IsBodyHtml = isHtml
                    };
                    mailMessage.To.Add(toEmail);

                    await client.SendMailAsync(mailMessage);
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<bool> SendAppointmentConfirmationEmailAsync(string toEmail, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime, string centerName, string centerAddress)
        {
            var subject = $"Appointment Confirmation - #{appointmentNumber}";
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Appointment Confirmation</h2>
                    <p>Your appointment has been successfully booked.</p>
                    
                    <div style='background-color: #f8f9fa; padding: 20px; border-radius: 5px; margin: 20px 0;'>
                        <h3>Appointment Details</h3>
                        <p><strong>Appointment Number:</strong> {appointmentNumber}</p>
                        <p><strong>Date:</strong> {appointmentDate:dddd, dd MMMM yyyy}</p>
                        <p><strong>Time:</strong> {appointmentTime:hh\\:mm tt}</p>
                        <p><strong>Training Center:</strong> {centerName}</p>
                        <p><strong>Address:</strong> {centerAddress}</p>
                    </div>
                    
                    <h3>Important Instructions:</h3>
                    <ul>
                        <li>Please arrive 15 minutes before your appointment time</li>
                        <li>Bring your original CNIC</li>
                        <li>Dress appropriately for training</li>
                        <li>Carry any required documents</li>
                    </ul>
                    
                    <p>If you need to cancel or have any questions, please contact us.</p>
                    
                    <hr>
                    <p style='color: #666; font-size: 12px;'>
                        This is an automated message. Please do not reply to this email.
                    </p>
                </body>
                </html>";

            return await SendEmailAsync(toEmail, subject, body);
        }

        public async Task<bool> SendPaymentConfirmationEmailAsync(string toEmail, string appointmentNumber, decimal amount, string paymentMethod, DateTime paymentDate)
        {
            var subject = $"Payment Confirmation - #{appointmentNumber}";
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Payment Confirmation</h2>
                    <p>Your payment has been successfully processed.</p>
                    
                    <div style='background-color: #f8f9fa; padding: 20px; border-radius: 5px; margin: 20px 0;'>
                        <h3>Payment Details</h3>
                        <p><strong>Appointment Number:</strong> {appointmentNumber}</p>
                        <p><strong>Amount Paid:</strong> PKR {amount:N2}</p>
                        <p><strong>Payment Method:</strong> {paymentMethod}</p>
                        <p><strong>Payment Date:</strong> {paymentDate:dd MMMM yyyy HH:mm}</p>
                        <p><strong>Status:</strong> <span style='color: green;'>Confirmed</span></p>
                    </div>
                    
                    <p>Your appointment is now confirmed. You will receive a reminder before your appointment date.</p>
                    
                    <hr>
                    <p style='color: #666; font-size: 12px;'>
                        This is an automated message. Please do not reply to this email.
                    </p>
                </body>
                </html>";

            return await SendEmailAsync(toEmail, subject, body);
        }

        public async Task<bool> SendCertificateEmailAsync(string toEmail, string certificateNumber, string userName, DateTime issueDate, string downloadLink)
        {
            var subject = $"Training Certificate - #{certificateNumber}";
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Congratulations on Completing Your Training!</h2>
                    <p>Dear {userName},</p>
                    
                    <p>We are pleased to inform you that you have successfully completed the training program.</p>
                    
                    <div style='background-color: #f8f9fa; padding: 20px; border-radius: 5px; margin: 20px 0; text-align: center;'>
                        <h3 style='color: #2c3e50;'>Certificate of Completion</h3>
                        <p><strong>Certificate Number:</strong> {certificateNumber}</p>
                        <p><strong>Issue Date:</strong> {issueDate:dd MMMM yyyy}</p>
                        <p><strong>Status:</strong> <span style='color: green;'>Verified</span></p>
                        
                        <div style='margin: 30px 0;'>
                            <a href='{downloadLink}' 
                               style='background-color: #3498db; color: white; padding: 12px 24px; 
                                      text-decoration: none; border-radius: 5px; font-weight: bold;'>
                                Download Certificate
                            </a>
                        </div>
                    </div>
                    
                    <h3>Certificate Features:</h3>
                    <ul>
                        <li>QR Code for verification</li>
                        <li>Officially recognized</li>
                        <li>Digital signature</li>
                        <li>Printable format</li>
                    </ul>
                    
                    <p>You can also verify your certificate anytime using the QR code scanner on our website.</p>
                    
                    <hr>
                    <p style='color: #666; font-size: 12px;'>
                        This is an automated message. Please do not reply to this email.
                    </p>
                </body>
                </html>";

            return await SendEmailAsync(toEmail, subject, body);
        }

        public async Task<bool> SendReminderEmailAsync(string toEmail, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime, string centerName)
        {
            var subject = $"Appointment Reminder - #{appointmentNumber}";
            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Appointment Reminder</h2>
                    <p>This is a reminder for your upcoming appointment.</p>
                    
                    <div style='background-color: #fff3cd; padding: 20px; border-radius: 5px; margin: 20px 0; border: 1px solid #ffeaa7;'>
                        <h3 style='color: #856404;'>Appointment Details</h3>
                        <p><strong>Appointment Number:</strong> {appointmentNumber}</p>
                        <p><strong>Date:</strong> {appointmentDate:dddd, dd MMMM yyyy}</p>
                        <p><strong>Time:</strong> {appointmentTime:hh\\:mm tt}</p>
                        <p><strong>Training Center:</strong> {centerName}</p>
                    </div>
                    
                    <h3>Please Remember:</h3>
                    <ul>
                        <li>Arrive 15 minutes early</li>
                        <li>Bring original CNIC</li>
                        <li>Carry any required documents</li>
                        <li>Dress code: Business casual</li>
                    </ul>
                    
                    <p><strong>Note:</strong> If you cannot attend, please cancel your appointment so others can use the slot.</p>
                    
                    <hr>
                    <p style='color: #666; font-size: 12px;'>
                        This is an automated reminder. Please do not reply to this email.
                    </p>
                </body>
                </html>";

            return await SendEmailAsync(toEmail, subject, body);
        }

        public async Task<bool> SendAssessmentResultEmailAsync(string toEmail, string userName, bool passed, decimal score, int totalQuestions, int correctAnswers)
        {
            var subject = passed ? "Assessment Passed - Congratulations!" : "Assessment Result";
            var statusColor = passed ? "green" : "red";
            var statusText = passed ? "PASSED" : "FAILED";

            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2>Assessment Result</h2>
                    <p>Dear {userName},</p>
                    
                    <div style='background-color: #f8f9fa; padding: 20px; border-radius: 5px; margin: 20px 0; text-align: center;'>
                        <h3>Your Assessment Result</h3>
                        <div style='font-size: 48px; color: {statusColor}; margin: 20px 0;'>
                            {statusText}
                        </div>
                        
                        <div style='display: flex; justify-content: center; gap: 30px; margin: 20px 0;'>
                            <div style='text-align: center;'>
                                <div style='font-size: 24px; font-weight: bold;'>{score}%</div>
                                <div style='font-size: 14px; color: #666;'>Score</div>
                            </div>
                            <div style='text-align: center;'>
                                <div style='font-size: 24px; font-weight: bold;'>{correctAnswers}/{totalQuestions}</div>
                                <div style='font-size: 14px; color: #666;'>Correct Answers</div>
                            </div>
                        </div>
                    </div>";

            if (passed)
            {
                body += $@"
                    <h3>Congratulations!</h3>
                    <p>You have successfully passed the assessment. Your certificate will be issued shortly.</p>
                    <p>You will receive another email with your certificate download link.</p>";
            }
            else
            {
                body += $@"
                    <h3>Next Steps</h3>
                    <p>Unfortunately, you did not pass the assessment this time. Here are your options:</p>
                    <ul>
                        <li>Review the training materials again</li>
                        <li>Retake the assessment (if allowed)</li>
                        <li>Contact support for assistance</li>
                    </ul>";
            }

            body += $@"
                    <hr>
                    <p style='color: #666; font-size: 12px;'>
                        This is an automated message. Please do not reply to this email.
                    </p>
                </body>
                </html>";

            return await SendEmailAsync(toEmail, subject, body);
        }
    }

}