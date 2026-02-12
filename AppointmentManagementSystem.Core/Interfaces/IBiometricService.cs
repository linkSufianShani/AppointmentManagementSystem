// AppointmentManagementSystem.Core/Interfaces/IBiometricService.cs
using AppointmentManagementSystem.Core.DTOs;
using System;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface IBiometricService
    {
        Task<ApiResponse<BiometricLogDto>> RecordFirstBiometricAsync(Guid appointmentId, string deviceId, string location);
        Task<ApiResponse<BiometricLogDto>> RecordSecondBiometricAsync(Guid appointmentId, string deviceId, string location);
        Task<ApiResponse<bool>> VerifyBiometricWithNADRAAsync(Guid appointmentId, string biometricData);
        Task<ApiResponse<BiometricLogDto>> GetBiometricLogAsync(Guid appointmentId, string biometricType);
        Task<ApiResponse<IEnumerable<BiometricLogDto>>> GetAppointmentBiometricsAsync(Guid appointmentId);
        Task<ApiResponse<bool>> ValidateBiometricTimeAsync(Guid appointmentId, string biometricType);
    }

    public class BiometricLogDto
    {
        public Guid Id { get; set; }
        public Guid AppointmentId { get; set; }
        public string BiometricType { get; set; }
        public DateTime BiometricTime { get; set; }
        public string Location { get; set; }
        public string DeviceId { get; set; }
        public bool IsVerified { get; set; }
        public TimeSpan? TimeDifference { get; set; }
    }
}