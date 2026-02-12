// AppointmentManagementSystem.Infrastructure/External/PaymentGatewayService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.External
{
    public class PaymentGatewayService : IPaymentGatewayService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public PaymentGatewayService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<PaymentResponse> ProcessPaymentAsync(PaymentRequest request)
        {
            try
            {
                switch (request.PaymentMethod.ToLower())
                {
                    case "jazzcash":
                        return await ProcessJazzCashPaymentAsync(request);
                    case "easypaisa":
                        return await ProcessEasyPaisaPaymentAsync(request);
                    case "banktransfer":
                        return await ProcessBankTransferAsync(request);
                    default:
                        return new PaymentResponse
                        {
                            Success = false,
                            Message = "Unsupported payment method"
                        };
                }
            }
            catch (Exception ex)
            {
                return new PaymentResponse
                {
                    Success = false,
                    Message = $"Payment processing error: {ex.Message}"
                };
            }
        }

        private async Task<PaymentResponse> ProcessJazzCashPaymentAsync(PaymentRequest request)
        {
            var jazzCashConfig = _configuration.GetSection("PaymentGateways:JazzCash");
            var apiUrl = jazzCashConfig["ApiUrl"];
            var merchantId = jazzCashConfig["MerchantId"];
            var password = jazzCashConfig["Password"];
            var hashKey = jazzCashConfig["HashKey"];

            var paymentRequest = new JazzCashPaymentRequest
            {
                pp_MerchantID = merchantId,
                pp_Password = password,
                pp_Amount = request.Amount.ToString("F2"),
                pp_TxnRefNo = Guid.NewGuid().ToString("N").Substring(0, 20),
                pp_TxnDateTime = DateTime.Now.ToString("yyyyMMddHHmmss"),
                pp_TxnType = "MWALLET",
                pp_BillReference = request.AppointmentNumber,
                pp_Description = $"Appointment Payment - {request.AppointmentNumber}",
                pp_Language = "EN",
                pp_ReturnURL = _configuration["PaymentGateways:ReturnUrl"],
                pp_CNIC = request.CNIC,
                pp_MobileNumber = request.PhoneNumber
            };

            // Generate hash
            paymentRequest.pp_SecureHash = GenerateJazzCashHash(paymentRequest, hashKey);

            var content = new StringContent(
                JsonConvert.SerializeObject(paymentRequest),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync($"{apiUrl}/PaymentAPI/API/2.0/Purchase", content);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var jazzCashResponse = JsonConvert.DeserializeObject<JazzCashPaymentResponse>(responseContent);

                return new PaymentResponse
                {
                    Success = jazzCashResponse.pp_ResponseCode == "000",
                    TransactionId = jazzCashResponse.pp_TxnRefNo,
                    Amount = request.Amount,
                    PaymentMethod = "JazzCash",
                    Message = jazzCashResponse.pp_ResponseMessage
                };
            }

            return new PaymentResponse
            {
                Success = false,
                Message = "JazzCash payment failed"
            };
        }

        private async Task<PaymentResponse> ProcessEasyPaisaPaymentAsync(PaymentRequest request)
        {
            var easyPaisaConfig = _configuration.GetSection("PaymentGateways:EasyPaisa");
            var apiUrl = easyPaisaConfig["ApiUrl"];
            var storeId = easyPaisaConfig["StoreId"];
            var hashKey = easyPaisaConfig["HashKey"];

            var paymentRequest = new EasyPaisaPaymentRequest
            {
                storeId = storeId,
                amount = request.Amount.ToString("F2"),
                orderId = Guid.NewGuid().ToString("N").Substring(0, 20),
                transactionDateTime = DateTime.Now.ToString("yyyyMMddHHmmss"),
                transactionType = "MWALLET",
                mobileAccountNo = request.PhoneNumber,
                emailAddress = request.Email,
                tokenExpiry = DateTime.Now.AddMinutes(15).ToString("yyyyMMddHHmmss")
            };

            // Generate hash
            paymentRequest.hashedRequest = GenerateEasyPaisaHash(paymentRequest, hashKey);

            var content = new StringContent(
                JsonConvert.SerializeObject(paymentRequest),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync($"{apiUrl}/easypay/Index.jsf", content);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var easyPaisaResponse = JsonConvert.DeserializeObject<EasyPaisaPaymentResponse>(responseContent);

                return new PaymentResponse
                {
                    Success = easyPaisaResponse.responseCode == "0000",
                    TransactionId = easyPaisaResponse.transactionId,
                    Amount = request.Amount,
                    PaymentMethod = "EasyPaisa",
                    Message = easyPaisaResponse.responseDesc
                };
            }

            return new PaymentResponse
            {
                Success = false,
                Message = "EasyPaisa payment failed"
            };
        }

        private async Task<PaymentResponse> ProcessBankTransferAsync(PaymentRequest request)
        {
            // For bank transfer, we just verify the transaction ID
            // In real implementation, this would integrate with bank APIs
            return new PaymentResponse
            {
                Success = !string.IsNullOrEmpty(request.TransactionId),
                TransactionId = request.TransactionId,
                Amount = request.Amount,
                PaymentMethod = "BankTransfer",
                Message = "Bank transfer payment recorded. Please wait for verification."
            };
        }

        private string GenerateJazzCashHash(JazzCashPaymentRequest request, string hashKey)
        {
            var hashString = $"{request.pp_Amount}{request.pp_BillReference}{request.pp_CNIC}" +
                           $"{request.pp_Description}{request.pp_Language}{request.pp_MerchantID}" +
                           $"{request.pp_MobileNumber}{request.pp_Password}{request.pp_ReturnURL}" +
                           $"{request.pp_TxnDateTime}{request.pp_TxnRefNo}{request.pp_TxnType}{hashKey}";

            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(hashString));
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        private string GenerateEasyPaisaHash(EasyPaisaPaymentRequest request, string hashKey)
        {
            var hashString = $"{request.storeId}{request.amount}{request.orderId}" +
                           $"{request.transactionDateTime}{request.transactionType}" +
                           $"{request.mobileAccountNo}{hashKey}";

            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(hashString));
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        public async Task<bool> VerifyPaymentAsync(string transactionId, string paymentMethod)
        {
            try
            {
                switch (paymentMethod.ToLower())
                {
                    case "jazzcash":
                        return await VerifyJazzCashPaymentAsync(transactionId);
                    case "easypaisa":
                        return await VerifyEasyPaisaPaymentAsync(transactionId);
                    case "banktransfer":
                        return true; // Bank transfers are manually verified
                    default:
                        return false;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        private async Task<bool> VerifyJazzCashPaymentAsync(string transactionId)
        {
            var jazzCashConfig = _configuration.GetSection("PaymentGateways:JazzCash");
            var apiUrl = jazzCashConfig["ApiUrl"];
            var merchantId = jazzCashConfig["MerchantId"];
            var password = jazzCashConfig["Password"];

            var verifyRequest = new
            {
                pp_MerchantID = merchantId,
                pp_Password = password,
                pp_TxnRefNo = transactionId
            };

            var content = new StringContent(
                JsonConvert.SerializeObject(verifyRequest),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync($"{apiUrl}/PaymentAPI/API/2.0/InquireTransaction", content);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var verifyResponse = JsonConvert.DeserializeObject<JazzCashVerifyResponse>(responseContent);
                return verifyResponse.pp_ResponseCode == "000" && verifyResponse.pp_TxnStatus == "PAID";
            }

            return false;
        }

        private async Task<bool> VerifyEasyPaisaPaymentAsync(string transactionId)
        {
            var easyPaisaConfig = _configuration.GetSection("PaymentGateways:EasyPaisa");
            var apiUrl = easyPaisaConfig["ApiUrl"];
            var storeId = easyPaisaConfig["StoreId"];

            var verifyRequest = new
            {
                storeId = storeId,
                transactionId = transactionId
            };

            var content = new StringContent(
                JsonConvert.SerializeObject(verifyRequest),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync($"{apiUrl}/easypay/Confirm.jsf", content);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var verifyResponse = JsonConvert.DeserializeObject<EasyPaisaVerifyResponse>(responseContent);
                return verifyResponse.responseCode == "0000" && verifyResponse.transactionStatus == "PAID";
            }

            return false;
        }
    }

}