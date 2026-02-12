// AppointmentManagementSystem.Core/Services/BiometricService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class BiometricService : IBiometricService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;
        private readonly INADRAIntegrationService _nadraService;

        public BiometricService(
            IUnitOfWork unitOfWork,
            IAuditService auditService,
            INADRAIntegrationService nadraService)
        {
            _unitOfWork = unitOfWork;
            _auditService = auditService;
            _nadraService = nadraService;
        }

        public async Task<ApiResponse<BiometricLogDto>> RecordFirstBiometricAsync(Guid appointmentId, string deviceId, string location)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<BiometricLogDto>.ErrorResponse("Appointment not found");

                // Check if appointment is confirmed
                if (appointment.StatusId != (int)Enums.AppointmentStatus.Confirmed &&
                    appointment.StatusId != (int)Enums.AppointmentStatus.Completed)
                    return ApiResponse<BiometricLogDto>.ErrorResponse("Appointment is not confirmed");

                // Check if first biometric already recorded
                var existingFirstBiometric = await _unitOfWork.BiometricLogs.GetFirstBiometricAsync(appointmentId);
                if (existingFirstBiometric != null)
                    return ApiResponse<BiometricLogDto>.ErrorResponse("First biometric already recorded");

                // Get user CNIC for NADRA verification
                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                if (user == null)
                    return ApiResponse<BiometricLogDto>.ErrorResponse("User not found");

                // Verify with NADRA (simulated)
                var nadraResponse = await _nadraService.VerifyCNICAsync(user.CNIC, user.FullName);
                var isVerified = nadraResponse?.Success == true;

                // Record biometric
                var biometricLog = new BiometricLog
                {
                    Id = Guid.NewGuid(),
                    AppointmentId = appointmentId,
                    UserId = appointment.UserId,
                    BiometricType = "First",
                    BiometricTime = DateTime.UtcNow,
                    Location = location,
                    DeviceId = deviceId,
                    IsVerified = isVerified,
                    NADRAResponse = System.Text.Json.JsonSerializer.Serialize(nadraResponse),
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.BiometricLogs.AddAsync(biometricLog);
                await _unitOfWork.CompleteAsync();

                // Log audit
                await _auditService.LogActionAsync(
                    null, // System action
                    "First Biometric Recorded",
                    "BiometricLog",
                    biometricLog.Id,
                    null,
                    $"First biometric recorded for appointment {appointment.AppointmentNumber}, Verified: {isVerified}");

                var biometricDto = MapToBiometricLogDto(biometricLog);
                return ApiResponse<BiometricLogDto>.SuccessResponse(biometricDto, "First biometric recorded successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<BiometricLogDto>.ErrorResponse($"Failed to record first biometric: {ex.Message}");
            }
        }

        public async Task<ApiResponse<BiometricLogDto>> RecordSecondBiometricAsync(Guid appointmentId, string deviceId, string location)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<BiometricLogDto>.ErrorResponse("Appointment not found");

                // Check if training is complete
                var isTrainingComplete = await _unitOfWork.TrainingProgress.IsTrainingCompleteAsync(appointmentId);
                if (!isTrainingComplete)
                    return ApiResponse<BiometricLogDto>.ErrorResponse("Training must be completed before second biometric");

                // Check if first biometric was recorded
                var firstBiometric = await _unitOfWork.BiometricLogs.GetFirstBiometricAsync(appointmentId);
                if (firstBiometric == null)
                    return ApiResponse<BiometricLogDto>.ErrorResponse("First biometric must be recorded before second biometric");

                // Check if second biometric already recorded
                var existingSecondBiometric = await _unitOfWork.BiometricLogs.GetSecondBiometricAsync(appointmentId);
                if (existingSecondBiometric != null)
                    return ApiResponse<BiometricLogDto>.ErrorResponse("Second biometric already recorded");

                // Verify with NADRA (simulated)
                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                var nadraResponse = await _nadraService.VerifyCNICAsync(user.CNIC, user.FullName);
                var isVerified = nadraResponse?.Success == true;

                // Record biometric
                var biometricLog = new BiometricLog
                {
                    Id = Guid.NewGuid(),
                    AppointmentId = appointmentId,
                    UserId = appointment.UserId,
                    BiometricType = "Second",
                    BiometricTime = DateTime.UtcNow,
                    Location = location,
                    DeviceId = deviceId,
                    IsVerified = isVerified,
                    NADRAResponse = System.Text.Json.JsonSerializer.Serialize(nadraResponse),
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.BiometricLogs.AddAsync(biometricLog);
                await _unitOfWork.CompleteAsync();

                // Calculate time difference
                var timeDifference = biometricLog.BiometricTime - firstBiometric.BiometricTime;

                // Log audit
                await _auditService.LogActionAsync(
                    null,
                    "Second Biometric Recorded",
                    "BiometricLog",
                    biometricLog.Id,
                    null,
                    $"Second biometric recorded for appointment {appointment.AppointmentNumber}, Time difference: {timeDifference}, Verified: {isVerified}");

                var biometricDto = MapToBiometricLogDto(biometricLog);
                biometricDto.TimeDifference = timeDifference;

                return ApiResponse<BiometricLogDto>.SuccessResponse(biometricDto, "Second biometric recorded successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<BiometricLogDto>.ErrorResponse($"Failed to record second biometric: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> VerifyBiometricWithNADRAAsync(Guid appointmentId, string biometricData)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<bool>.ErrorResponse("Appointment not found");

                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                if (user == null)
                    return ApiResponse<bool>.ErrorResponse("User not found");

                // Convert biometric data (base64 string) to byte array
                var biometricBytes = Convert.FromBase64String(biometricData);

                // Verify with NADRA
                var nadraResponse = await _nadraService.VerifyBiometricAsync(user.CNIC, biometricBytes);
                var isVerified = nadraResponse?.Success == true;

                // Update biometric logs if they exist
                var biometricLogs = await _unitOfWork.BiometricLogs.GetAppointmentBiometricsAsync(appointmentId);
                foreach (var log in biometricLogs)
                {
                    log.IsVerified = isVerified;
                    log.NADRAResponse = System.Text.Json.JsonSerializer.Serialize(nadraResponse);
                    await _unitOfWork.BiometricLogs.UpdateAsync(log);
                }

                await _unitOfWork.CompleteAsync();

                // Log audit
                await _auditService.LogActionAsync(
                    null,
                    "Biometric NADRA Verification",
                    "Appointment",
                    appointmentId,
                    null,
                    $"Biometric verified with NADRA: {isVerified}");

                return ApiResponse<bool>.SuccessResponse(isVerified, $"Biometric verification {(isVerified ? "passed" : "failed")}");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to verify biometric with NADRA: {ex.Message}");
            }
        }

        public async Task<ApiResponse<BiometricLogDto>> GetBiometricLogAsync(Guid appointmentId, string biometricType)
        {
            try
            {
                BiometricLog biometricLog = null;

                if (biometricType == "First")
                    biometricLog = await _unitOfWork.BiometricLogs.GetFirstBiometricAsync(appointmentId);
                else if (biometricType == "Second")
                    biometricLog = await _unitOfWork.BiometricLogs.GetSecondBiometricAsync(appointmentId);
                else
                    return ApiResponse<BiometricLogDto>.ErrorResponse("Invalid biometric type");

                if (biometricLog == null)
                    return ApiResponse<BiometricLogDto>.ErrorResponse($"{biometricType} biometric not found");

                var biometricDto = MapToBiometricLogDto(biometricLog);

                // Calculate time difference for second biometric
                if (biometricType == "Second")
                {
                    var firstBiometric = await _unitOfWork.BiometricLogs.GetFirstBiometricAsync(appointmentId);
                    if (firstBiometric != null)
                    {
                        biometricDto.TimeDifference = biometricLog.BiometricTime - firstBiometric.BiometricTime;
                    }
                }

                return ApiResponse<BiometricLogDto>.SuccessResponse(biometricDto, "Biometric log retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<BiometricLogDto>.ErrorResponse($"Failed to get biometric log: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<BiometricLogDto>>> GetAppointmentBiometricsAsync(Guid appointmentId)
        {
            try
            {
                var biometricLogs = await _unitOfWork.BiometricLogs.GetAppointmentBiometricsAsync(appointmentId);
                var biometricDtos = biometricLogs.Select(MapToBiometricLogDto).ToList();

                // Calculate time difference for second biometric
                var firstBiometric = biometricLogs.FirstOrDefault(b => b.BiometricType == "First");
                var secondBiometric = biometricLogs.FirstOrDefault(b => b.BiometricType == "Second");

                if (firstBiometric != null && secondBiometric != null)
                {
                    var timeDifference = secondBiometric.BiometricTime - firstBiometric.BiometricTime;
                    var secondBiometricDto = biometricDtos.FirstOrDefault(b => b.BiometricType == "Second");
                    if (secondBiometricDto != null)
                    {
                        secondBiometricDto.TimeDifference = timeDifference;
                    }
                }

                return ApiResponse<IEnumerable<BiometricLogDto>>.SuccessResponse(biometricDtos, "Biometric logs retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<BiometricLogDto>>.ErrorResponse($"Failed to get biometric logs: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> ValidateBiometricTimeAsync(Guid appointmentId, string biometricType)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<bool>.ErrorResponse("Appointment not found");

                var currentTime = DateTime.UtcNow;
                var appointmentDateTime = appointment.AppointmentDate.Date + appointment.AppointmentTime;

                // Calculate time difference
                var timeDifference = currentTime - appointmentDateTime;

                // Define allowed time windows
                TimeSpan allowedEarlyArrival = TimeSpan.FromMinutes(-30); // 30 minutes early
                TimeSpan allowedLateArrival = TimeSpan.FromMinutes(15);   // 15 minutes late

                if (biometricType == "First")
                {
                    // First biometric should be within 30 minutes before to 15 minutes after appointment
                    if (timeDifference < allowedEarlyArrival || timeDifference > allowedLateArrival)
                    {
                        return ApiResponse<bool>.SuccessResponse(false, $"First biometric must be recorded between 30 minutes before and 15 minutes after appointment time. Current difference: {timeDifference.TotalMinutes:F0} minutes");
                    }
                }
                else if (biometricType == "Second")
                {
                    // Second biometric should be after training completion
                    var isTrainingComplete = await _unitOfWork.TrainingProgress.IsTrainingCompleteAsync(appointmentId);
                    if (!isTrainingComplete)
                        return ApiResponse<bool>.SuccessResponse(false, "Training must be completed before second biometric");

                    // Check minimum training duration (e.g., at least 2 hours after first biometric)
                    var firstBiometric = await _unitOfWork.BiometricLogs.GetFirstBiometricAsync(appointmentId);
                    if (firstBiometric != null)
                    {
                        var trainingDuration = currentTime - firstBiometric.BiometricTime;
                        var minTrainingDuration = TimeSpan.FromHours(2);

                        if (trainingDuration < minTrainingDuration)
                        {
                            return ApiResponse<bool>.SuccessResponse(false, $"Minimum training duration of {minTrainingDuration.TotalHours} hours not reached. Current duration: {trainingDuration.TotalHours:F1} hours");
                        }
                    }
                }

                return ApiResponse<bool>.SuccessResponse(true, "Biometric time validation passed");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to validate biometric time: {ex.Message}");
            }
        }

        private BiometricLogDto MapToBiometricLogDto(BiometricLog biometricLog)
        {
            return new BiometricLogDto
            {
                Id = biometricLog.Id,
                AppointmentId = biometricLog.AppointmentId,
                BiometricType = biometricLog.BiometricType,
                BiometricTime = biometricLog.BiometricTime,
                Location = biometricLog.Location,
                DeviceId = biometricLog.DeviceId,
                IsVerified = biometricLog.IsVerified
            };
        }
    }
}