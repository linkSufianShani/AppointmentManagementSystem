// AppointmentManagementSystem.Core/Services/TrainingService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class TrainingService : ITrainingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;
        private readonly INotificationService _notificationService;
        private readonly IConfiguration _configuration;

        public TrainingService(
            IUnitOfWork unitOfWork,
            IAuditService auditService,
            INotificationService notificationService,
            IConfiguration configuration)
        {
            _unitOfWork = unitOfWork;
            _auditService = auditService;
            _notificationService = notificationService;
            _configuration = configuration;
        }

        public async Task<ApiResponse<TrainingModuleDto>> CreateModuleAsync(TrainingModuleDto request, Guid adminId)
        {
            try
            {
                // Check if module code already exists
                var existingModule = await _unitOfWork.TrainingModules.GetByModuleCodeAsync(request.ModuleCode);
                if (existingModule != null)
                    return ApiResponse<TrainingModuleDto>.ErrorResponse("Module code already exists");

                // Create new training module
                var module = new TrainingModule
                {
                    Id = Guid.NewGuid(),
                    ModuleCode = request.ModuleCode,
                    Title = request.Title,
                    Description = request.Description,
                    DurationMinutes = request.DurationMinutes,
                    IsMandatory = request.IsMandatory,
                    IsActive = true,
                    ContentType = request.ContentType,
                    ContentUrl = request.ContentUrl,
                    CreatedBy = adminId,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.TrainingModules.AddAsync(module);
                await _unitOfWork.CompleteAsync();

                // Log audit
                await _auditService.LogActionAsync(
                    adminId,
                    "Training Module Created",
                    "TrainingModule",
                    module.Id,
                    null,
                    $"Module {module.ModuleCode} created: {module.Title}");

                var moduleDto = MapToTrainingModuleDto(module);
                return ApiResponse<TrainingModuleDto>.SuccessResponse(moduleDto, "Training module created successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<TrainingModuleDto>.ErrorResponse($"Failed to create training module: {ex.Message}");
            }
        }

        public async Task<ApiResponse<TrainingModuleDto>> UpdateModuleAsync(Guid moduleId, TrainingModuleDto request)
        {
            try
            {
                var module = await _unitOfWork.TrainingModules.GetByIdAsync(moduleId);
                if (module == null || !module.IsActive)
                    return ApiResponse<TrainingModuleDto>.ErrorResponse("Training module not found");

                // Check if module code is being changed and if it already exists
                if (module.ModuleCode != request.ModuleCode)
                {
                    var existingModule = await _unitOfWork.TrainingModules.GetByModuleCodeAsync(request.ModuleCode);
                    if (existingModule != null && existingModule.Id != moduleId)
                        return ApiResponse<TrainingModuleDto>.ErrorResponse("Module code already exists");
                }

                var oldValues = $"Title: {module.Title}, Duration: {module.DurationMinutes}, Mandatory: {module.IsMandatory}";

                // Update module details
                module.ModuleCode = request.ModuleCode;
                module.Title = request.Title;
                module.Description = request.Description;
                module.DurationMinutes = request.DurationMinutes;
                module.IsMandatory = request.IsMandatory;
                module.ContentType = request.ContentType;
                module.ContentUrl = request.ContentUrl;
                module.UpdatedAt = DateTime.UtcNow;

                await _unitOfWork.TrainingModules.UpdateAsync(module);
                await _unitOfWork.CompleteAsync();

                // Log audit
                var newValues = $"Title: {module.Title}, Duration: {module.DurationMinutes}, Mandatory: {module.IsMandatory}";
                await _auditService.LogActionAsync(
                    module.CreatedBy,
                    "Training Module Updated",
                    "TrainingModule",
                    module.Id,
                    oldValues,
                    newValues);

                var moduleDto = MapToTrainingModuleDto(module);
                return ApiResponse<TrainingModuleDto>.SuccessResponse(moduleDto, "Training module updated successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<TrainingModuleDto>.ErrorResponse($"Failed to update training module: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<TrainingModuleDto>>> GetAllModulesAsync()
        {
            try
            {
                var modules = await _unitOfWork.TrainingModules.GetActiveModulesAsync();
                var moduleDtos = modules.Select(MapToTrainingModuleDto).ToList();

                return ApiResponse<IEnumerable<TrainingModuleDto>>.SuccessResponse(moduleDtos, "Training modules retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<TrainingModuleDto>>.ErrorResponse($"Failed to get training modules: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<TrainingModuleDto>>> GetModulesByAppointmentAsync(Guid appointmentId)
        {
            try
            {
                var modules = await _unitOfWork.TrainingModules.GetActiveModulesAsync();
                var moduleDtos = new List<TrainingModuleDto>();

                foreach (var module in modules)
                {
                    var progress = await _unitOfWork.TrainingProgress.GetByAppointmentAndModuleAsync(appointmentId, module.Id);
                    var moduleDto = MapToTrainingModuleDto(module);

                    if (progress != null)
                    {
                        moduleDto.ProgressPercentage = progress.ProgressPercentage;
                        moduleDto.IsCompleted = progress.IsCompleted;
                    }

                    moduleDtos.Add(moduleDto);
                }

                return ApiResponse<IEnumerable<TrainingModuleDto>>.SuccessResponse(moduleDtos, "Training modules retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<TrainingModuleDto>>.ErrorResponse($"Failed to get training modules: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> UpdateTrainingProgressAsync(TrainingProgressRequest request)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(request.AppointmentId);
                if (appointment == null)
                    return ApiResponse<bool>.ErrorResponse("Appointment not found");

                // Check if training is allowed
                if (appointment.StatusId != (int)Enums.AppointmentStatus.Completed &&
                    appointment.StatusId != (int)Enums.AppointmentStatus.Confirmed)
                    return ApiResponse<bool>.ErrorResponse("Training cannot be started for this appointment");

                // Start training if not already started
                await _unitOfWork.TrainingProgress.StartTrainingAsync(request.AppointmentId, request.ModuleId);

                // Update progress
                var success = await _unitOfWork.TrainingProgress.UpdateProgressAsync(
                    request.AppointmentId,
                    request.ModuleId,
                    request.ProgressPercentage,
                    request.MarkAsCompleted);

                if (!success)
                    return ApiResponse<bool>.ErrorResponse("Failed to update training progress");

                // Check if all mandatory modules are completed
                if (request.MarkAsCompleted)
                {
                    var isTrainingComplete = await _unitOfWork.TrainingProgress.IsTrainingCompleteAsync(request.AppointmentId);
                    if (isTrainingComplete)
                    {
                        await MarkTrainingCompleteAsync(request.AppointmentId);
                    }
                }

                // Log audit
                await _auditService.LogActionAsync(
                    appointment.UserId,
                    "Training Progress Updated",
                    "TrainingProgress",
                    request.AppointmentId,
                    null,
                    $"Module: {request.ModuleId}, Progress: {request.ProgressPercentage}%, Completed: {request.MarkAsCompleted}");

                return ApiResponse<bool>.SuccessResponse(true, "Training progress updated successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to update training progress: {ex.Message}");
            }
        }

        public async Task<ApiResponse<AssessmentResultDto>> SubmitAssessmentAsync(AssessmentRequest request)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(request.AppointmentId);
                if (appointment == null)
                    return ApiResponse<AssessmentResultDto>.ErrorResponse("Appointment not found");

                // Check if training is complete
                var isTrainingComplete = await _unitOfWork.TrainingProgress.IsTrainingCompleteAsync(request.AppointmentId);
                if (!isTrainingComplete)
                    return ApiResponse<AssessmentResultDto>.ErrorResponse("Training must be completed before assessment");

                // Check if already passed assessment
                var hasPassed = await _unitOfWork.Assessments.HasPassedAssessmentAsync(request.AppointmentId);
                if (hasPassed)
                    return ApiResponse<AssessmentResultDto>.ErrorResponse("Assessment already passed");

                // Check if retake is allowed
                var canRetake = await _unitOfWork.Assessments.CanRetakeAssessmentAsync(request.AppointmentId);
                if (!canRetake)
                    return ApiResponse<AssessmentResultDto>.ErrorResponse("Maximum retakes reached");

                // Calculate score (simplified - in real app, you'd validate against correct answers)
                var totalQuestions = request.Answers?.Count ?? 0;
                var correctAnswers = CalculateCorrectAnswers(request.Answers); // Implement based on your question bank
                var score = totalQuestions > 0 ? (decimal)correctAnswers / totalQuestions * 100 : 0;
                var passed = score >= 70; // Passing threshold

                // Get retake count
                var retakeCount = await _unitOfWork.Assessments.GetRetakeCountAsync(request.AppointmentId);

                // Create assessment record
                var assessment = new Assessment
                {
                    Id = Guid.NewGuid(),
                    AppointmentId = request.AppointmentId,
                    UserId = appointment.UserId,
                    TotalQuestions = totalQuestions,
                    CorrectAnswers = correctAnswers,
                    Score = score,
                    Passed = passed,
                    AssessmentDate = DateTime.UtcNow,
                    TimeTakenMinutes = 60, // Default, should be calculated
                    IsRetakeAllowed = true,
                    MaxRetakes = 3,
                    CurrentRetake = retakeCount + 1
                };

                await _unitOfWork.Assessments.AddAsync(assessment);
                await _unitOfWork.CompleteAsync();

                // If passed, generate certificate
                if (passed)
                {
                    await GenerateCertificateAsync(appointment);
                }

                // Send notification
                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                if (user != null && !string.IsNullOrEmpty(user.Email))
                {
                    await _notificationService.SendAssessmentResultEmailAsync(
                        user.Email,
                        user.FullName,
                        passed,
                        score,
                        totalQuestions,
                        correctAnswers);
                }

                // Log audit
                await _auditService.LogActionAsync(
                    appointment.UserId,
                    "Assessment Submitted",
                    "Assessment",
                    assessment.Id,
                    null,
                    $"Score: {score}%, Passed: {passed}, Retake: {assessment.CurrentRetake}");

                var result = new AssessmentResultDto
                {
                    AssessmentId = assessment.Id,
                    TotalQuestions = totalQuestions,
                    CorrectAnswers = correctAnswers,
                    Score = score,
                    Passed = passed,
                    CanRetake = !passed && assessment.CurrentRetake < assessment.MaxRetakes,
                    RetakesLeft = passed ? 0 : assessment.MaxRetakes - assessment.CurrentRetake
                };

                return ApiResponse<AssessmentResultDto>.SuccessResponse(result, "Assessment submitted successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<AssessmentResultDto>.ErrorResponse($"Failed to submit assessment: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> MarkTrainingCompleteAsync(Guid appointmentId)
        {
            try
            {
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId);
                if (appointment == null)
                    return ApiResponse<bool>.ErrorResponse("Appointment not found");

                // Check if all mandatory modules are completed
                var isComplete = await _unitOfWork.TrainingProgress.IsTrainingCompleteAsync(appointmentId);
                if (!isComplete)
                    return ApiResponse<bool>.ErrorResponse("Not all mandatory training modules are completed");

                // Update appointment status if needed
                if (appointment.StatusId == (int)Enums.AppointmentStatus.Confirmed)
                {
                    appointment.StatusId = (int)Enums.AppointmentStatus.Completed;
                    await _unitOfWork.Appointments.UpdateAsync(appointment);
                }

                // Record second biometric (simulated)
                await _unitOfWork.BiometricLogs.RecordBiometricAsync(
                    appointmentId,
                    appointment.UserId,
                    "Second",
                    "TrainingSystem",
                    "Training Completion");

                // Send notification
                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                if (user != null)
                {
                    await _notificationService.SendSMSAsync(
                        user.PhoneNumber,
                        $"Congratulations! Your training is complete. You can now take the assessment.");
                }

                // Log audit
                await _auditService.LogActionAsync(
                    appointment.UserId,
                    "Training Completed",
                    "Appointment",
                    appointmentId,
                    null,
                    "All mandatory training modules completed");

                return ApiResponse<bool>.SuccessResponse(true, "Training marked as complete");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to mark training as complete: {ex.Message}");
            }
        }

        public async Task<ApiResponse<decimal>> GetTrainingProgressAsync(Guid appointmentId)
        {
            try
            {
                var progress = await _unitOfWork.TrainingProgress.GetOverallProgressAsync(appointmentId);
                return ApiResponse<decimal>.SuccessResponse(progress, "Training progress retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<decimal>.ErrorResponse($"Failed to get training progress: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> CheckTrainingCompletionAsync(Guid appointmentId)
        {
            try
            {
                var isComplete = await _unitOfWork.TrainingProgress.IsTrainingCompleteAsync(appointmentId);
                return ApiResponse<bool>.SuccessResponse(isComplete, "Training completion check completed");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to check training completion: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<TrainingProgress>>> GetUserTrainingProgressAsync(Guid userId)
        {
            try
            {
                var progress = await _unitOfWork.TrainingProgress.GetUserProgressAsync(userId);
                return ApiResponse<IEnumerable<TrainingProgress>>.SuccessResponse(progress, "Training progress retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<TrainingProgress>>.ErrorResponse($"Failed to get training progress: {ex.Message}");
            }
        }

        private async Task GenerateCertificateAsync(Appointment appointment)
        {
            try
            {
                // Check if certificate already exists
                var existingCert = await _unitOfWork.Certificates.GetCertificateByAppointmentAsync(appointment.Id);
                if (existingCert != null)
                    return;

                var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(appointment.TrainingCenterId);

                // Generate certificate number
                var certificateNumber = $"CERT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}";

                // Generate QR code URL (simplified)
                var qrCodeUrl = $"/api/certificates/verify/{certificateNumber}";

                // Create certificate
                var certificate = new Certificate
                {
                    Id = Guid.NewGuid(),
                    CertificateNumber = certificateNumber,
                    AppointmentId = appointment.Id,
                    UserId = appointment.UserId,
                    TrainingCenterId = appointment.TrainingCenterId,
                    IssueDate = DateTime.UtcNow,
                    ExpiryDate = DateTime.UtcNow.AddYears(1),
                    QRCodeUrl = qrCodeUrl,
                    CertificateUrl = $"/certificates/download/{certificateNumber}",
                    StatusId = (int)Enums.CertificationStatus.Certified,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Certificates.AddAsync(certificate);
                await _unitOfWork.CompleteAsync();

                // Send notification
                if (user != null)
                {
                    await _notificationService.SendTrainingCompletionAsync(
                        user.PhoneNumber,
                        certificateNumber);

                    if (!string.IsNullOrEmpty(user.Email))
                    {
                        await _notificationService.SendCertificateEmailAsync(
                            user.Email,
                            certificateNumber,
                            user.FullName,
                            certificate.IssueDate,
                            certificate.CertificateUrl);
                    }
                }

                // Log audit
                await _auditService.LogActionAsync(
                    appointment.UserId,
                    "Certificate Generated",
                    "Certificate",
                    certificate.Id,
                    null,
                    $"Certificate {certificateNumber} issued for appointment {appointment.AppointmentNumber}");
            }
            catch (Exception)
            {
                // Log error but don't fail the assessment
            }
        }

        private int CalculateCorrectAnswers(List<QuestionAnswer> answers)
        {
            // Implement your logic to check answers against correct answers in database
            // For now, return a simplified version
            return answers?.Count(a => !string.IsNullOrEmpty(a.SelectedOption)) ?? 0;
        }

        private TrainingModuleDto MapToTrainingModuleDto(TrainingModule module)
        {
            return new TrainingModuleDto
            {
                Id = module.Id,
                ModuleCode = module.ModuleCode,
                Title = module.Title,
                Description = module.Description,
                DurationMinutes = module.DurationMinutes,
                IsMandatory = module.IsMandatory,
                ContentType = module.ContentType,
                ContentUrl = module.ContentUrl
            };
        }
    }
}