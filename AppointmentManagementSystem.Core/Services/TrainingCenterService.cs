// AppointmentManagementSystem.Core/Services/TrainingCenterService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class TrainingCenterService : ITrainingCenterService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;
        private readonly INotificationService _notificationService;

        public TrainingCenterService(
            IUnitOfWork unitOfWork,
            IAuditService auditService,
            INotificationService notificationService)
        {
            _unitOfWork = unitOfWork;
            _auditService = auditService;
            _notificationService = notificationService;
        }

        public async Task<ApiResponse<TrainingCenterDto>> CreateCenterAsync(TrainingCenterDto request, Guid adminId)
        {
            try
            {
                // Check if center code already exists
                var existingCenter = await _unitOfWork.TrainingCenters.GetByCenterCodeAsync(request.CenterCode);
                if (existingCenter != null)
                    return ApiResponse<TrainingCenterDto>.ErrorResponse("Center code already exists");

                // Create new training center
                var center = new TrainingCenter
                {
                    Id = Guid.NewGuid(),
                    CenterCode = request.CenterCode,
                    CenterName = request.CenterName,
                    City = request.City,
                    Address = request.Address,
                    Capacity = request.Capacity,
                    ContactPerson = request.ContactPerson,
                    ContactPhone = request.ContactPhone,
                    Email = request.Email,
                    IsActive = true,
                    IsApproved = false, // Requires ministry approval
                    DailyQuota = request.DailyQuota,
                    CurrentAllocation = 0,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.TrainingCenters.AddAsync(center);
                await _unitOfWork.CompleteAsync();

                // Log audit
                await _auditService.LogActionAsync(
                    adminId,
                    "Training Center Created",
                    "TrainingCenter",
                    center.Id,
                    null,
                    $"Center {center.CenterCode} created in {center.City}");

                var centerDto = MapToTrainingCenterDto(center);
                return ApiResponse<TrainingCenterDto>.SuccessResponse(centerDto, "Training center created successfully. Awaiting ministry approval.");
            }
            catch (Exception ex)
            {
                return ApiResponse<TrainingCenterDto>.ErrorResponse($"Failed to create training center: {ex.Message}");
            }
        }

        public async Task<ApiResponse<TrainingCenterDto>> UpdateCenterAsync(Guid centerId, TrainingCenterDto request)
        {
            try
            {
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(centerId);
                if (center == null || !center.IsActive)
                    return ApiResponse<TrainingCenterDto>.ErrorResponse("Training center not found");

                // Check if center code is being changed and if it already exists
                if (center.CenterCode != request.CenterCode)
                {
                    var existingCenter = await _unitOfWork.TrainingCenters.GetByCenterCodeAsync(request.CenterCode);
                    if (existingCenter != null && existingCenter.Id != centerId)
                        return ApiResponse<TrainingCenterDto>.ErrorResponse("Center code already exists");
                }

                var oldValues = $"Name: {center.CenterName}, City: {center.City}, Capacity: {center.Capacity}, Quota: {center.DailyQuota}";

                // Update center details
                center.CenterCode = request.CenterCode;
                center.CenterName = request.CenterName;
                center.City = request.City;
                center.Address = request.Address;
                center.Capacity = request.Capacity;
                center.ContactPerson = request.ContactPerson;
                center.ContactPhone = request.ContactPhone;
                center.Email = request.Email;
                center.DailyQuota = request.DailyQuota;

                await _unitOfWork.TrainingCenters.UpdateAsync(center);
                await _unitOfWork.CompleteAsync();

                // Log audit
                var newValues = $"Name: {center.CenterName}, City: {center.City}, Capacity: {center.Capacity}, Quota: {center.DailyQuota}";
                await _auditService.LogActionAsync(
                    null, // System update
                    "Training Center Updated",
                    "TrainingCenter",
                    center.Id,
                    oldValues,
                    newValues);

                var centerDto = MapToTrainingCenterDto(center);
                return ApiResponse<TrainingCenterDto>.SuccessResponse(centerDto, "Training center updated successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<TrainingCenterDto>.ErrorResponse($"Failed to update training center: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> ApproveCenterAsync(Guid centerId, Guid ministryId)
        {
            try
            {
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(centerId);
                if (center == null || !center.IsActive)
                    return ApiResponse<bool>.ErrorResponse("Training center not found");

                if (center.IsApproved)
                    return ApiResponse<bool>.ErrorResponse("Training center is already approved");

                center.IsApproved = true;
                center.ApprovedBy = ministryId;
                center.ApprovedDate = DateTime.UtcNow;

                await _unitOfWork.TrainingCenters.UpdateAsync(center);
                await _unitOfWork.CompleteAsync();

                // Send notification to center contact
                if (!string.IsNullOrEmpty(center.Email))
                {
                    await _notificationService.SendEmailAsync(
                        center.Email,
                        "Training Center Approved",
                        $"Your training center '{center.CenterName}' has been approved by the Ministry. You can now start accepting appointments.",
                        true);
                }

                // Log audit
                await _auditService.LogActionAsync(
                    ministryId,
                    "Training Center Approved",
                    "TrainingCenter",
                    center.Id,
                    "IsApproved: false",
                    "IsApproved: true");

                return ApiResponse<bool>.SuccessResponse(true, "Training center approved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to approve training center: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> DisableCenterAsync(Guid centerId, Guid ministryId, string reason)
        {
            try
            {
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(centerId);
                if (center == null || !center.IsActive)
                    return ApiResponse<bool>.ErrorResponse("Training center not found");

                // Cancel all future appointments
                var futureAppointments = (await _unitOfWork.Appointments.FindAsync(a =>
                    a.TrainingCenterId == centerId &&
                    a.AppointmentDate >= DateTime.Today &&
                    (a.StatusId == (int)Enums.AppointmentStatus.Pending ||
                     a.StatusId == (int)Enums.AppointmentStatus.Booked ||
                     a.StatusId == (int)Enums.AppointmentStatus.Confirmed)))
                    .ToList();

                foreach (var appointment in futureAppointments)
                {
                    appointment.StatusId = (int)Enums.AppointmentStatus.Cancelled;
                    appointment.UpdatedAt = DateTime.UtcNow;
                    appointment.CancelledAt = DateTime.UtcNow;
                    appointment.CancelledBy = ministryId;

                    // Decrement counts
                    await _unitOfWork.TrainingCenters.DecrementAllocationAsync(centerId);
                    await _unitOfWork.AppointmentSlots.DecrementBookedCountAsync(appointment.SlotId);

                    // Notify users
                    var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                    if (user != null)
                    {
                        await _notificationService.SendSMSAsync(
                            user.PhoneNumber,
                            $"Your appointment #{appointment.AppointmentNumber} has been cancelled because the training center has been disabled. Reason: {reason}");
                    }
                }

                // Disable the center
                center.IsActive = false;
                center.IsApproved = false;
                await _unitOfWork.TrainingCenters.UpdateAsync(center);
                await _unitOfWork.CompleteAsync();

                // Notify center contact
                if (!string.IsNullOrEmpty(center.Email))
                {
                    await _notificationService.SendEmailAsync(
                        center.Email,
                        "Training Center Disabled",
                        $"Your training center '{center.CenterName}' has been disabled by the Ministry. Reason: {reason}",
                        true);
                }

                // Log audit
                await _auditService.LogActionAsync(
                    ministryId,
                    "Training Center Disabled",
                    "TrainingCenter",
                    center.Id,
                    "IsActive: true",
                    $"IsActive: false, Reason: {reason}, Cancelled appointments: {futureAppointments.Count}");

                return ApiResponse<bool>.SuccessResponse(true, $"Training center disabled successfully. {futureAppointments.Count} appointments cancelled.");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to disable training center: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<TrainingCenterDto>>> GetCentersByCityAsync(string city)
        {
            try
            {
                var centers = await _unitOfWork.TrainingCenters.GetCentersByCityAsync(city);
                var centerDtos = centers.Select(MapToTrainingCenterDto).ToList();

                return ApiResponse<IEnumerable<TrainingCenterDto>>.SuccessResponse(centerDtos, "Training centers retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<TrainingCenterDto>>.ErrorResponse($"Failed to get training centers: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<TrainingCenterDto>>> GetAllCentersAsync()
        {
            try
            {
                var centers = await _unitOfWork.TrainingCenters.GetApprovedCentersAsync();
                var centerDtos = centers.Select(MapToTrainingCenterDto).ToList();

                return ApiResponse<IEnumerable<TrainingCenterDto>>.SuccessResponse(centerDtos, "Training centers retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<TrainingCenterDto>>.ErrorResponse($"Failed to get training centers: {ex.Message}");
            }
        }
        public async Task<ApiResponse<CenterDashboardDto>> GetCenterDashboardAsync(Guid centerId)
        {
            try
            {
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(centerId);
                if (center == null || !center.IsActive)
                    return ApiResponse<CenterDashboardDto>.ErrorResponse("Training center not found");

                var today = DateTime.Today;
                var todayAppointments = (await _unitOfWork.Appointments.GetTodayAppointmentsByCenterAsync(centerId)).ToList();

                // Fix: Create DailyAppointmentDto properly
                var dailyAppointments = new List<DailyAppointmentDto>();

                foreach (var appointment in todayAppointments)
                {
                    var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                    var biometricDone = await _unitOfWork.BiometricLogs.HasFirstBiometricAsync(appointment.Id);
                    var trainingCompleted = await _unitOfWork.TrainingProgress.IsTrainingCompleteAsync(appointment.Id);

                    dailyAppointments.Add(new DailyAppointmentDto
                    {
                        TimeSlot = appointment.AppointmentTime.ToString(@"hh\:mm"),
                        CandidateName = user?.FullName,
                        CNIC = user?.CNIC,
                        Status = ((Enums.AppointmentStatus)appointment.StatusId).ToString(),
                        BiometricDone = biometricDone,
                        TrainingCompleted = trainingCompleted
                    });
                }

                var dashboard = new CenterDashboardDto
                {
                    CenterId = center.Id,
                    CenterName = center.CenterName,
                    TodayAppointments = todayAppointments.Count,
                    CompletedToday = todayAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                    PendingToday = todayAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Confirmed),
                    MonthlyCandidates = await GetMonthlyCandidateCountAsync(centerId, today.Month, today.Year),
                    MonthlySuccessRate = await GetMonthlySuccessRateAsync(centerId, today.Month, today.Year),
                    DailyAppointments = dailyAppointments // Fixed: Use the properly created list
                };

                return ApiResponse<CenterDashboardDto>.SuccessResponse(dashboard, "Center dashboard retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<CenterDashboardDto>.ErrorResponse($"Failed to get center dashboard: {ex.Message}");
            }
        }
        public async Task<ApiResponse<bool>> UpdateCenterAllocationAsync(CenterAllocationRequest request)
        {
            try
            {
                // Update allocation logic for a specific center or city
                // This is where the allocation algorithm would be configured

                // For now, we'll update the center's daily quota
                if (request.CenterId != Guid.Empty)
                {
                    var center = await _unitOfWork.TrainingCenters.GetByIdAsync(request.CenterId);
                    if (center == null)
                        return ApiResponse<bool>.ErrorResponse("Training center not found");

                    center.DailyQuota = request.DailyQuota;
                    await _unitOfWork.TrainingCenters.UpdateAsync(center);
                }
                else if (!string.IsNullOrEmpty(request.City))
                {
                    var centers = await _unitOfWork.TrainingCenters.GetCentersByCityAsync(request.City);
                    foreach (var center in centers)
                    {
                        center.DailyQuota = request.DailyQuota;
                        await _unitOfWork.TrainingCenters.UpdateAsync(center);
                    }
                }

                await _unitOfWork.CompleteAsync();

                // Update system configuration for retake percentage
                await _unitOfWork.SystemConfigurations.SetConfigValueAsync(
                    "MaxRetakePercentage",
                    request.RetakePercentage.ToString());

                // Log audit
                await _auditService.LogActionAsync(
                    null,
                    "Center Allocation Updated",
                    "System",
                    null,
                    null,
                    $"City: {request.City}, CenterId: {request.CenterId}, DailyQuota: {request.DailyQuota}, RetakePercentage: {request.RetakePercentage}");

                return ApiResponse<bool>.SuccessResponse(true, "Center allocation updated successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to update center allocation: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<CenterPerformanceDto>>> GetCenterPerformanceAsync(string city = null, int? month = null, int? year = null)
        {
            try
            {
                var currentMonth = month ?? DateTime.Today.Month;
                var currentYear = year ?? DateTime.Today.Year;

                var centers = await _unitOfWork.TrainingCenters.GetApprovedCentersAsync();
                if (!string.IsNullOrEmpty(city))
                    centers = centers.Where(c => c.City == city).ToList();

                var performanceData = new List<CenterPerformanceDto>();

                foreach (var center in centers)
                {
                    var appointments = (await _unitOfWork.Appointments.FindAsync(a =>
                        a.TrainingCenterId == center.Id &&
                        a.AppointmentDate.Month == currentMonth &&
                        a.AppointmentDate.Year == currentYear))
                        .ToList();

                    var totalCandidates = appointments.Count;
                    var successfulCandidates = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed);
                    var failedCandidates = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Missed ||
                                                                  a.StatusId == (int)Enums.AppointmentStatus.NoShow);
                    var noShowCount = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.NoShow);

                    var successRate = totalCandidates > 0 ? (decimal)successfulCandidates / totalCandidates * 100 : 0;

                    performanceData.Add(new CenterPerformanceDto
                    {
                        CenterName = center.CenterName,
                        City = center.City,
                        TotalCandidates = totalCandidates,
                        SuccessfulCandidates = successfulCandidates,
                        FailedCandidates = failedCandidates,
                        NoShowCount = noShowCount,
                        AverageScore = await GetCenterAverageScoreAsync(center.Id, currentMonth, currentYear),
                        SuccessRate = successRate
                    });
                }

                return ApiResponse<IEnumerable<CenterPerformanceDto>>.SuccessResponse(performanceData, "Center performance data retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<CenterPerformanceDto>>.ErrorResponse($"Failed to get center performance: {ex.Message}");
            }
        }

        public async Task<ApiResponse<TrainingCenterDto>> GetCenterByIdAsync(Guid centerId)
        {
            try
            {
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(centerId);
                if (center == null || !center.IsActive)
                    return ApiResponse<TrainingCenterDto>.ErrorResponse("Training center not found");

                var centerDto = MapToTrainingCenterDto(center);
                return ApiResponse<TrainingCenterDto>.SuccessResponse(centerDto, "Training center retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<TrainingCenterDto>.ErrorResponse($"Failed to get training center: {ex.Message}");
            }
        }

        private async Task<int> GetMonthlyCandidateCountAsync(Guid centerId, int month, int year)
        {
            var appointments = await _unitOfWork.Appointments.FindAsync(a =>
                a.TrainingCenterId == centerId &&
                a.AppointmentDate.Month == month &&
                a.AppointmentDate.Year == year);

            return appointments.Count();
        }

        private async Task<decimal> GetMonthlySuccessRateAsync(Guid centerId, int month, int year)
        {
            var appointments = (await _unitOfWork.Appointments.FindAsync(a =>
                a.TrainingCenterId == centerId &&
                a.AppointmentDate.Month == month &&
                a.AppointmentDate.Year == year))
                .ToList();

            if (!appointments.Any())
                return 0;

            var completedCount = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed);
            return (decimal)completedCount / appointments.Count * 100;
        }

        private async Task<decimal> GetCenterAverageScoreAsync(Guid centerId, int month, int year)
        {
            var appointments = await _unitOfWork.Appointments.FindAsync(a =>
                a.TrainingCenterId == centerId &&
                a.AppointmentDate.Month == month &&
                a.AppointmentDate.Year == year);

            var appointmentIds = appointments.Select(a => a.Id).ToList();
            var assessments = await _unitOfWork.Assessments.FindAsync(a =>
                appointmentIds.Contains(a.AppointmentId) &&
                a.Score.HasValue);

            if (!assessments.Any())
                return 0;

            return assessments.Average(a => a.Score.Value);
        }

        private TrainingCenterDto MapToTrainingCenterDto(TrainingCenter center)
        {
            return new TrainingCenterDto
            {
                Id = center.Id,
                CenterCode = center.CenterCode,
                CenterName = center.CenterName,
                City = center.City,
                Address = center.Address,
                Capacity = center.Capacity,
                ContactPerson = center.ContactPerson,
                ContactPhone = center.ContactPhone,
                Email = center.Email,
                IsApproved = center.IsApproved,
                DailyQuota = center.DailyQuota,
                CurrentAllocation = center.CurrentAllocation,
                AvailableSlots = center.DailyQuota - center.CurrentAllocation
            };
        }
    }
}