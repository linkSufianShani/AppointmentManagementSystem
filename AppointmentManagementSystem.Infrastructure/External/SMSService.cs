// AppointmentManagementSystem.Infrastructure/External/SMSService.cs
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.External
{
    public class SMSService : ISMSService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public SMSService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<bool> SendSMSAsync(string phoneNumber, string message)
        {
            try
            {
                var smsProvider = _configuration["SMS:Provider"];

                switch (smsProvider.ToLower())
                {
                    case "twilio":
                        return await SendViaTwilioAsync(phoneNumber, message);
                    case "telenor":
                        return await SendViaTelenorAsync(phoneNumber, message);
                    case "mobilink":
                        return await SendViaMobilinkAsync(phoneNumber, message);
                    default:
                        return await SendViaGenericAPIAsync(phoneNumber, message);
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        private async Task<bool> SendViaTwilioAsync(string phoneNumber, string message)
        {
            var accountSid = _configuration["SMS:Twilio:AccountSid"];
            var authToken = _configuration["SMS:Twilio:AuthToken"];
            var fromNumber = _configuration["SMS:Twilio:FromNumber"];

            var request = new
            {
                From = fromNumber,
                To = phoneNumber,
                Body = message
            };

            var content = new StringContent(
                JsonConvert.SerializeObject(request),
                Encoding.UTF8,
                "application/json");

            var authBytes = Encoding.ASCII.GetBytes($"{accountSid}:{authToken}");
            _httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBytes));

            var response = await _httpClient.PostAsync(
                $"https://api.twilio.com/2010-04-01/Accounts/{accountSid}/Messages.json",
                content);

            return response.IsSuccessStatusCode;
        }

        private async Task<bool> SendViaTelenorAsync(string phoneNumber, string message)
        {
            var apiKey = _configuration["SMS:Telenor:ApiKey"];
            var sender = _configuration["SMS:Telenor:Sender"];

            var request = new
            {
                key = apiKey,
                to = phoneNumber,
                sender = sender,
                message = message
            };

            var content = new StringContent(
                JsonConvert.SerializeObject(request),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync("https://telenorcsms.com.pk:27677/corporate_sms2/api/sendsms.jsp", content);
            return response.IsSuccessStatusCode;
        }

        private async Task<bool> SendViaMobilinkAsync(string phoneNumber, string message)
        {
            var username = _configuration["SMS:Mobilink:Username"];
            var password = _configuration["SMS:Mobilink:Password"];
            var sender = _configuration["SMS:Mobilink:Sender"];

            var request = new
            {
                username = username,
                password = password,
                to = phoneNumber,
                from = sender,
                message = message,
                coding = "3" // Unicode
            };

            var content = new StringContent(
                JsonConvert.SerializeObject(request),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync("http://203.215.182.72:2468/sendsms_url.html", content);
            return response.IsSuccessStatusCode;
        }

        private async Task<bool> SendViaGenericAPIAsync(string phoneNumber, string message)
        {
            var bypassMode = _configuration["SMS:BypassMode"];

            if (bypassMode == "True")
            {
                return true; // Skip actual sending
            }

            var apiUrl = _configuration["SMS:GenericApi:Url"];
            var apiKey = _configuration["SMS:GenericApi:ApiKey"];
            var sender = _configuration["SMS:GenericApi:Sender"];

            // If no configuration, bypass
            if (string.IsNullOrEmpty(apiUrl) || string.IsNullOrEmpty(apiKey))
            {
                Console.WriteLine($"SMS Generic API not configured. Would send to {phoneNumber}: {message}");
                return true;
            }

            try
            {
                var request = new
                {
                    api_key = apiKey,
                    to = phoneNumber,
                    from = sender,
                    message = message
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(request),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.PostAsync(apiUrl, content);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SMS Generic API Error: {ex.Message}");
                return false;
            }
        }
        public async Task<bool> SendOTPAsync(string phoneNumber, string otp)
        {
            var message = $"Your OTP for Appointment Management System is: {otp}. This OTP is valid for 5 minutes.";
            return await SendSMSAsync(phoneNumber, message);
        }

        public async Task<bool> SendAppointmentConfirmationAsync(string phoneNumber, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime)
        {
            var message = $"Your appointment #{appointmentNumber} is confirmed for {appointmentDate:dd-MMM-yyyy} at {appointmentTime:hh\\:mm tt}. Please arrive 15 minutes early.";
            return await SendSMSAsync(phoneNumber, message);
        }

        public async Task<bool> SendPaymentConfirmationAsync(string phoneNumber, string appointmentNumber, decimal amount)
        {
            var message = $"Payment of PKR {amount:N2} for appointment #{appointmentNumber} has been confirmed. Thank you for using our service.";
            return await SendSMSAsync(phoneNumber, message);
        }

        public async Task<bool> SendReminderAsync(string phoneNumber, string appointmentNumber, DateTime appointmentDate, TimeSpan appointmentTime)
        {
            var message = $"Reminder: Your appointment #{appointmentNumber} is scheduled for tomorrow ({appointmentDate:dd-MMM-yyyy}) at {appointmentTime:hh\\:mm tt}. Please bring your original CNIC.";
            return await SendSMSAsync(phoneNumber, message);
        }

        public async Task<bool> SendTrainingCompletionAsync(string phoneNumber, string certificateNumber)
        {
            var message = $"Congratulations! Your training is complete. Certificate #{certificateNumber} has been issued. You can download it from your dashboard.";
            return await SendSMSAsync(phoneNumber, message);
        }

        public async Task<bool> SendBulkSMSAsync(List<string> phoneNumbers, string message)
        {
            var success = true;
            foreach (var phoneNumber in phoneNumbers)
            {
                var result = await SendSMSAsync(phoneNumber, message);
                if (!result) success = false;
            }
            return success;
        }
    }

}