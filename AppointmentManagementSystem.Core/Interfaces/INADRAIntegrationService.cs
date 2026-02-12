// AppointmentManagementSystem.Core/Interfaces/INADRAIntegrationService.cs
using System;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface INADRAIntegrationService
    {
        Task<NADRAResponse> VerifyCNICAsync(string cnic, string name, DateTime? dob = null);
        Task<NADRAResponse> VerifyBiometricAsync(string cnic, byte[] biometricData);
    }

    public class NADRAVerificationRequest
    {
        public string CNIC { get; set; }
        public string FullName { get; set; }
        public DateTime? DateOfBirth { get; set; }
    }

    public class NADRABiometricRequest
    {
        public string CNIC { get; set; }
        public string BiometricData { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class NADRAResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public NADRAData Data { get; set; }
        public string TransactionId { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class NADRAData
    {
        public string CNIC { get; set; }
        public string Name { get; set; }
        public string FatherName { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string Address { get; set; }
        public bool IsVerified { get; set; }
        public string VerificationScore { get; set; }
    }
}