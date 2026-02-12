// AppointmentManagementSystem.Core/Interfaces/IPaymentGatewayService.cs
using AppointmentManagementSystem.Core.DTOs;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{


    public interface IPaymentGatewayService
    {
        Task<PaymentResponse> ProcessPaymentAsync(PaymentRequest request);
        Task<bool> VerifyPaymentAsync(string transactionId, string paymentMethod);
    }
    public class JazzCashPaymentRequest
    {
        public string pp_MerchantID { get; set; }
        public string pp_Password { get; set; }
        public string pp_Amount { get; set; }
        public string pp_TxnRefNo { get; set; }
        public string pp_TxnDateTime { get; set; }
        public string pp_TxnType { get; set; }
        public string pp_BillReference { get; set; }
        public string pp_Description { get; set; }
        public string pp_Language { get; set; }
        public string pp_ReturnURL { get; set; }
        public string pp_CNIC { get; set; }
        public string pp_MobileNumber { get; set; }
        public string pp_SecureHash { get; set; }
    }

    public class JazzCashPaymentResponse
    {
        public string pp_ResponseCode { get; set; }
        public string pp_ResponseMessage { get; set; }
        public string pp_TxnRefNo { get; set; }
        public string pp_AuthCode { get; set; }
    }

    public class JazzCashVerifyResponse
    {
        public string pp_ResponseCode { get; set; }
        public string pp_ResponseMessage { get; set; }
        public string pp_TxnRefNo { get; set; }
        public string pp_TxnStatus { get; set; }
        public string pp_Amount { get; set; }
    }

    public class EasyPaisaPaymentRequest
    {
        public string storeId { get; set; }
        public string amount { get; set; }
        public string orderId { get; set; }
        public string transactionDateTime { get; set; }
        public string transactionType { get; set; }
        public string mobileAccountNo { get; set; }
        public string emailAddress { get; set; }
        public string tokenExpiry { get; set; }
        public string hashedRequest { get; set; }
    }

    public class EasyPaisaPaymentResponse
    {
        public string responseCode { get; set; }
        public string responseDesc { get; set; }
        public string transactionId { get; set; }
        public string orderId { get; set; }
    }

    public class EasyPaisaVerifyResponse
    {
        public string responseCode { get; set; }
        public string responseDesc { get; set; }
        public string transactionId { get; set; }
        public string transactionStatus { get; set; }
        public string amount { get; set; }
    }
}