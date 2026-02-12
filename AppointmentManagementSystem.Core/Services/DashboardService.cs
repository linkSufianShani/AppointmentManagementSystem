// AppointmentManagementSystem.Core/Services/DashboardService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;

        public DashboardService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<ApiResponse<MinistryDashboardDto>> GetMinistryDashboardAsync(string city = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var startDate = fromDate ?? DateTime.Today.AddMonths(-1);
                var endDate = toDate ?? DateTime.Today;

                // Get all approved centers
                var centers = await _unitOfWork.TrainingCenters.GetApprovedCentersAsync();
                if (!string.IsNullOrEmpty(city))
                    centers = centers.Where(c => c.City == city).ToList();

                var centerIds = centers.Select(c => c.Id).ToList();

                // Get appointments for these centers
                var appointments = (await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate))
                    .Where(a => centerIds.Contains(a.TrainingCenterId))
                    .ToList();

                // Get certificates issued in this period
                var certificates = (await _unitOfWork.Certificates.FindAsync(c =>
                    c.IssueDate >= startDate && c.IssueDate <= endDate))
                    .ToList();

                // City-wise data
                var cityWiseData = new List<CityWiseDataDto>();
                var cities = centers.Select(c => c.City).Distinct();

                foreach (var c in cities)
                {
                    var cityCenters = centers.Where(ct => ct.City == c).ToList();
                    var cityCenterIds = cityCenters.Select(ct => ct.Id).ToList();
                    var cityAppointments = appointments.Where(a => cityCenterIds.Contains(a.TrainingCenterId)).ToList();
                    var cityCertificates = certificates.Where(cert => cityCenterIds.Contains(cert.TrainingCenterId)).ToList();

                    // Calculate average score for this city
                    var cityScores = new List<decimal>();
                    foreach (var app in cityAppointments)
                    {
                        var assessment = await _unitOfWork.Assessments.GetByAppointmentAsync(app.Id);
                        if (assessment?.Score.HasValue == true)
                            cityScores.Add(assessment.Score.Value);
                    }

                    cityWiseData.Add(new CityWiseDataDto
                    {
                        City = c,
                        TotalCenters = cityCenters.Count,
                        TotalCandidates = cityAppointments.Count,
                        CertifiedCandidates = cityCertificates.Count(cer => cer.StatusId == (int)Enums.CertificationStatus.Certified),
                        AverageScore = cityScores.Any() ? Math.Round(cityScores.Average(), 2) : 0
                    });
                }

                // Center performance
                var performanceList = new List<CenterPerformanceDto>();
                foreach (var center in centers.Take(10))
                {
                    var centerAppointments = appointments.Where(a => a.TrainingCenterId == center.Id).ToList();
                    var centerCertificates = certificates.Where(c => c.TrainingCenterId == center.Id).ToList();

                    performanceList.Add(new CenterPerformanceDto
                    {
                        CenterName = center.CenterName,
                        City = center.City,
                        TotalCandidates = centerAppointments.Count,
                        SuccessfulCandidates = centerAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                        FailedCandidates = centerAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Missed || a.StatusId == (int)Enums.AppointmentStatus.NoShow),
                        NoShowCount = centerAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.NoShow),
                        AverageScore = await GetCenterAverageScoreAsync(center.Id, startDate, endDate),
                        SuccessRate = centerAppointments.Any()
                            ? Math.Round((decimal)centerAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed) / centerAppointments.Count * 100, 2)
                            : 0
                    });
                }

                var dashboard = new MinistryDashboardDto
                {
                    TotalCenters = centers.Count(),
                    TotalCandidates = appointments.Count,
                    CertifiedCandidates = certificates.Count(c => c.StatusId == (int)Enums.CertificationStatus.Certified),
                    CertificationRate = appointments.Any()
                        ? Math.Round((decimal)certificates.Count(c => c.StatusId == (int)Enums.CertificationStatus.Certified) / appointments.Count * 100, 2)
                        : 0,
                    CityWiseData = cityWiseData,
                    TopPerformers = performanceList.OrderByDescending(p => p.SuccessRate).Take(5).ToList(),
                    LowPerformers = performanceList.Where(p => p.SuccessRate < 50).OrderBy(p => p.SuccessRate).Take(5).ToList()
                };

                return ApiResponse<MinistryDashboardDto>.SuccessResponse(dashboard, "Ministry dashboard retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<MinistryDashboardDto>.ErrorResponse($"Failed to get ministry dashboard: {ex.Message}");
            }
        }

        public async Task<ApiResponse<SuperAdminDashboardDto>> GetSuperAdminDashboardAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var startDate = fromDate ?? DateTime.Today.AddMonths(-1);
                var endDate = toDate ?? DateTime.Today;

                // Get all appointments
                var appointments = (await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate)).ToList();

                // Get all users
                var totalUsers = await _unitOfWork.Users.CountAsync(u => u.IsActive);

                // Get all centers
                var centers = await _unitOfWork.TrainingCenters.GetAllAsync();
                var totalCenters = centers.Count(c => c.IsActive);

                // Calculate revenue
                var totalRevenue = appointments
                    .Where(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Paid)
                    .Sum(a => a.Amount ?? 0);

                // Identify ghost candidates (paid but not attended)
                var ghostCandidates = appointments
                    .Where(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Paid &&
                               (a.StatusId == (int)Enums.AppointmentStatus.Missed ||
                                a.StatusId == (int)Enums.AppointmentStatus.NoShow))
                    .ToList();

                // Pipeline status
                var pipelineStatus = new PipelineStatusDto
                {
                    Applied = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Pending),
                    InTraining = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Confirmed),
                    Allocated = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Booked),
                    Completed = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                    Certified = (await _unitOfWork.Certificates.FindAsync(c =>
                        c.IssueDate >= startDate && c.IssueDate <= endDate &&
                        c.StatusId == (int)Enums.CertificationStatus.Certified)).Count()
                };

                // Payment status breakdown
                var paymentStatus = new List<PaymentStatusDto>
                {
                    new PaymentStatusDto
                    {
                        Status = "Paid",
                        Count = appointments.Count(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Paid),
                        TotalAmount = appointments.Where(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Paid).Sum(a => a.Amount ?? 0)
                    },
                    new PaymentStatusDto
                    {
                        Status = "Pending",
                        Count = appointments.Count(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Pending),
                        TotalAmount = appointments.Where(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Pending).Sum(a => a.Amount ?? 0)
                    },
                    new PaymentStatusDto
                    {
                        Status = "Failed",
                        Count = appointments.Count(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Failed),
                        TotalAmount = appointments.Where(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Failed).Sum(a => a.Amount ?? 0)
                    },
                    new PaymentStatusDto
                    {
                        Status = "Refunded",
                        Count = appointments.Count(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Refunded),
                        TotalAmount = appointments.Where(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Refunded).Sum(a => a.Amount ?? 0)
                    }
                };

                var dashboard = new SuperAdminDashboardDto
                {
                    TotalUsers = totalUsers,
                    TotalCenters = totalCenters,
                    TotalAppointments = appointments.Count,
                    TotalRevenue = totalRevenue,
                    ActiveAppointments = appointments.Count(a =>
                        a.StatusId == (int)Enums.AppointmentStatus.Pending ||
                        a.StatusId == (int)Enums.AppointmentStatus.Booked ||
                        a.StatusId == (int)Enums.AppointmentStatus.Confirmed),
                    PendingPayments = appointments.Count(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Pending),
                    TodayAppointments = appointments.Count(a => a.AppointmentDate.Date == DateTime.Today),
                    GhostCandidates = ghostCandidates.Count,
                    GhostRevenue = ghostCandidates.Sum(a => a.Amount ?? 0),
                    PipelineStatus = pipelineStatus,
                    PaymentStatus = paymentStatus
                };

                return ApiResponse<SuperAdminDashboardDto>.SuccessResponse(dashboard, "Super admin dashboard retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<SuperAdminDashboardDto>.ErrorResponse($"Failed to get super admin dashboard: {ex.Message}");
            }
        }

        public async Task<ApiResponse<CenterDashboardDto>> GetCenterDashboardAsync(Guid centerId, DateTime date)
        {
            try
            {
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(centerId);
                if (center == null)
                    return ApiResponse<CenterDashboardDto>.ErrorResponse("Training center not found");

                // Today's appointments
                var todayAppointments = await _unitOfWork.Appointments.GetTodayAppointmentsByCenterAsync(centerId);

                // Monthly statistics
                var monthStart = new DateTime(date.Year, date.Month, 1);
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                var monthlyAppointments = (await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(monthStart, monthEnd))
                    .Where(a => a.TrainingCenterId == centerId)
                    .ToList();

                // Daily appointments with details
                var dailyAppointments = new List<DailyAppointmentDto>();
                foreach (var app in todayAppointments.OrderBy(a => a.AppointmentTime))
                {
                    var user = await _unitOfWork.Users.GetByIdAsync(app.UserId);
                    var hasFirstBiometric = await _unitOfWork.BiometricLogs.HasFirstBiometricAsync(app.Id);
                    var isTrainingComplete = await _unitOfWork.TrainingProgress.IsTrainingCompleteAsync(app.Id);
                    var hasCertificate = await _unitOfWork.Certificates.GetCertificateByAppointmentAsync(app.Id) != null;

                    dailyAppointments.Add(new DailyAppointmentDto
                    {
                        AppointmentId = app.Id,
                        AppointmentNumber = app.AppointmentNumber,
                        TimeSlot = app.AppointmentTime.ToString(@"hh\:mm"),
                        CandidateName = user?.FullName ?? "Unknown",
                        CNIC = user?.CNIC ?? "Unknown",
                        Status = ((Enums.AppointmentStatus)app.StatusId).ToString(),
                        PaymentStatus = ((Enums.PaymentStatus)app.PaymentStatusId).ToString(),
                        BiometricDone = hasFirstBiometric,
                        TrainingCompleted = isTrainingComplete,
                        CertificateIssued = hasCertificate,
                        IsRetake = app.IsRetake
                    });
                }

                var dashboard = new CenterDashboardDto
                {
                    CenterId = center.Id,
                    CenterCode = center.CenterCode,
                    CenterName = center.CenterName,
                    City = center.City,
                    TodayDate = date,
                    TodayAppointments = todayAppointments.Count(),
                    CompletedToday = todayAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                    PendingToday = todayAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Confirmed),
                    MissedToday = todayAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Missed || a.StatusId == (int)Enums.AppointmentStatus.NoShow),
                    TotalCapacity = center.DailyQuota,
                    UsedCapacity = center.CurrentAllocation,
                    AvailableSlots = Math.Max(0, center.DailyQuota - center.CurrentAllocation),
                    MonthlyCandidates = monthlyAppointments.Count,
                    MonthlyCompleted = monthlyAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                    MonthlySuccessRate = monthlyAppointments.Any()
                        ? Math.Round((decimal)monthlyAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed) / monthlyAppointments.Count * 100, 2)
                        : 0,
                    DailyAppointments = dailyAppointments
                };

                return ApiResponse<CenterDashboardDto>.SuccessResponse(dashboard, "Center dashboard retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<CenterDashboardDto>.ErrorResponse($"Failed to get center dashboard: {ex.Message}");
            }
        }

        public async Task<ApiResponse<OEPDashboardDto>> GetOEPDashboardAsync(Guid oepId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var oep = await _unitOfWork.OEPs.GetByIdAsync(oepId);
                if (oep == null)
                    return ApiResponse<OEPDashboardDto>.ErrorResponse("OEP not found");

                var startDate = fromDate ?? DateTime.Today.AddMonths(-6);
                var endDate = toDate ?? DateTime.Today;

                // Get OEP appointments
                var appointments = (await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oepId, startDate, endDate)).ToList();

                // Get certificates for these appointments
                var certificates = new List<Certificate>();
                foreach (var app in appointments)
                {
                    var cert = await _unitOfWork.Certificates.GetCertificateByAppointmentAsync(app.Id);
                    if (cert != null)
                        certificates.Add(cert);
                }

                // Monthly reports
                var monthlyReports = new List<MonthlyReportDto>();
                var currentDate = new DateTime(startDate.Year, startDate.Month, 1);

                while (currentDate <= endDate)
                {
                    var monthStart = currentDate;
                    var monthEnd = monthStart.AddMonths(1).AddDays(-1);

                    var monthAppointments = appointments
                        .Where(a => a.AppointmentDate >= monthStart && a.AppointmentDate <= monthEnd)
                        .ToList();

                    var monthCertificates = certificates
                        .Where(c => c.IssueDate >= monthStart && c.IssueDate <= monthEnd)
                        .ToList();

                    monthlyReports.Add(new MonthlyReportDto
                    {
                        Month = monthStart.ToString("MMMM"),
                        Year = monthStart.Year,
                        TotalBookings = monthAppointments.Count,
                        Completed = monthAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                        Failed = monthAppointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Missed || a.StatusId == (int)Enums.AppointmentStatus.NoShow),
                        Certified = monthCertificates.Count(c => c.StatusId == (int)Enums.CertificationStatus.Certified)
                    });

                    currentDate = currentDate.AddMonths(1);
                }

                var dashboard = new OEPDashboardDto
                {
                    OEPId = oep.Id,
                    LicenseNumber = oep.LicenseNumber,
                    OrganizationName = oep.OrganizationName,
                    ContactPerson = oep.ContactPerson,
                    ContactPhone = oep.ContactPhone,
                    Email = oep.Email,
                    TotalCandidates = appointments.Count,
                    PendingCandidates = appointments.Count(a =>
                        a.StatusId == (int)Enums.AppointmentStatus.Pending ||
                        a.StatusId == (int)Enums.AppointmentStatus.Booked ||
                        a.StatusId == (int)Enums.AppointmentStatus.Confirmed),
                    CompletedCandidates = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                    CertifiedCandidates = certificates.Count(c => c.StatusId == (int)Enums.CertificationStatus.Certified),
                    FailedCandidates = appointments.Count(a =>
                        a.StatusId == (int)Enums.AppointmentStatus.Missed ||
                        a.StatusId == (int)Enums.AppointmentStatus.NoShow),
                    SuccessRate = appointments.Any()
                        ? Math.Round((decimal)appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed) / appointments.Count * 100, 2)
                        : 0,
                    MonthlyReports = monthlyReports
                };

                return ApiResponse<OEPDashboardDto>.SuccessResponse(dashboard, "OEP dashboard retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<OEPDashboardDto>.ErrorResponse($"Failed to get OEP dashboard: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<AppointmentDto>>> GetRecentActivitiesAsync(int roleId, Guid userId, int count = 10)
        {
            try
            {
                var activities = new List<AppointmentDto>();

                switch (roleId)
                {
                    case (int)Enums.UserRole.Citizen:
                        var userAppointments = await _unitOfWork.Appointments.GetUserAppointmentsAsync(userId);
                        activities = userAppointments
                            .OrderByDescending(a => a.CreatedAt)
                            .Take(count)
                            .Select(async a => new AppointmentDto
                            {
                                Id = a.Id,
                                AppointmentNumber = a.AppointmentNumber,
                                UserName = (await _unitOfWork.Users.GetByIdAsync(a.UserId))?.FullName,
                                UserCNIC = (await _unitOfWork.Users.GetByIdAsync(a.UserId))?.CNIC,
                                TrainingCenterName = (await _unitOfWork.TrainingCenters.GetByIdAsync(a.TrainingCenterId))?.CenterName,
                                TrainingCenterCity = (await _unitOfWork.TrainingCenters.GetByIdAsync(a.TrainingCenterId))?.City,
                                AppointmentDate = a.AppointmentDate,
                                AppointmentTime = a.AppointmentTime,
                                Status = ((Enums.AppointmentStatus)a.StatusId).ToString(),
                                PaymentStatus = ((Enums.PaymentStatus)a.PaymentStatusId).ToString(),
                                Amount = a.Amount,
                                IsRetake = a.IsRetake,
                                CreatedAt = a.CreatedAt,
                                HasCertificate = await _unitOfWork.Certificates.GetCertificateByAppointmentAsync(a.Id) != null
                            })
                            .Select(t => t.Result)
                            .ToList();
                        break;

                    case (int)Enums.UserRole.TrainingCenter:
                        var center = await GetCenterByUserIdAsync(userId);
                        if (center != null)
                        {
                            var centerAppointments = await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(
                                DateTime.Today.AddDays(-30), DateTime.Today);
                            activities = centerAppointments
                                .Where(a => a.TrainingCenterId == center.Id)
                                .OrderByDescending(a => a.CreatedAt)
                                .Take(count)
                                .Select(async a => new AppointmentDto
                                {
                                    Id = a.Id,
                                    AppointmentNumber = a.AppointmentNumber,
                                    UserName = (await _unitOfWork.Users.GetByIdAsync(a.UserId))?.FullName,
                                    UserCNIC = (await _unitOfWork.Users.GetByIdAsync(a.UserId))?.CNIC,
                                    AppointmentDate = a.AppointmentDate,
                                    AppointmentTime = a.AppointmentTime,
                                    Status = ((Enums.AppointmentStatus)a.StatusId).ToString(),
                                    PaymentStatus = ((Enums.PaymentStatus)a.PaymentStatusId).ToString(),
                                    CreatedAt = a.CreatedAt
                                })
                                .Select(t => t.Result)
                                .ToList();
                        }
                        break;

                    case (int)Enums.UserRole.Ministry:
                    case (int)Enums.UserRole.SuperAdmin:
                        var allAppointments = await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(
                            DateTime.Today.AddDays(-7), DateTime.Today);
                        activities = allAppointments
                            .OrderByDescending(a => a.CreatedAt)
                            .Take(count)
                            .Select(async a => new AppointmentDto
                            {
                                Id = a.Id,
                                AppointmentNumber = a.AppointmentNumber,
                                UserName = (await _unitOfWork.Users.GetByIdAsync(a.UserId))?.FullName,
                                UserCNIC = (await _unitOfWork.Users.GetByIdAsync(a.UserId))?.CNIC,
                                TrainingCenterName = (await _unitOfWork.TrainingCenters.GetByIdAsync(a.TrainingCenterId))?.CenterName,
                                TrainingCenterCity = (await _unitOfWork.TrainingCenters.GetByIdAsync(a.TrainingCenterId))?.City,
                                AppointmentDate = a.AppointmentDate,
                                AppointmentTime = a.AppointmentTime,
                                Status = ((Enums.AppointmentStatus)a.StatusId).ToString(),
                                PaymentStatus = ((Enums.PaymentStatus)a.PaymentStatusId).ToString(),
                                CreatedAt = a.CreatedAt
                            })
                            .Select(t => t.Result)
                            .ToList();
                        break;

                    case (int)Enums.UserRole.OEP:
                        var oep = await _unitOfWork.OEPs.GetByUserIdAsync(userId);
                        if (oep != null)
                        {
                            var oepAppointments = await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oep.Id,
                                DateTime.Today.AddDays(-30), DateTime.Today);
                            activities = oepAppointments
                                .OrderByDescending(a => a.CreatedAt)
                                .Take(count)
                                .Select(async a => new AppointmentDto
                                {
                                    Id = a.Id,
                                    AppointmentNumber = a.AppointmentNumber,
                                    UserName = (await _unitOfWork.Users.GetByIdAsync(a.UserId))?.FullName,
                                    UserCNIC = (await _unitOfWork.Users.GetByIdAsync(a.UserId))?.CNIC,
                                    TrainingCenterName = (await _unitOfWork.TrainingCenters.GetByIdAsync(a.TrainingCenterId))?.CenterName,
                                    AppointmentDate = a.AppointmentDate,
                                    AppointmentTime = a.AppointmentTime,
                                    Status = ((Enums.AppointmentStatus)a.StatusId).ToString(),
                                    PaymentStatus = ((Enums.PaymentStatus)a.PaymentStatusId).ToString(),
                                    CreatedAt = a.CreatedAt
                                })
                                .Select(t => t.Result)
                                .ToList();
                        }
                        break;
                }

                return ApiResponse<IEnumerable<AppointmentDto>>.SuccessResponse(activities, "Recent activities retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<AppointmentDto>>.ErrorResponse($"Failed to get recent activities: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<object>>> GetChartsDataAsync(string chartType, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var startDate = fromDate ?? DateTime.Today.AddMonths(-6);
                var endDate = toDate ?? DateTime.Today;

                IEnumerable<object> chartData = chartType.ToLower() switch
                {
                    "appointments_by_date" => await GetAppointmentsByDateChartAsync(startDate, endDate),
                    "appointments_by_city" => await GetAppointmentsByCityChartAsync(startDate, endDate),
                    "appointments_by_status" => await GetAppointmentsByStatusChartAsync(startDate, endDate),
                    "payments_by_method" => await GetPaymentsByMethodChartAsync(startDate, endDate),
                    "centers_by_performance" => await GetCentersByPerformanceChartAsync(startDate, endDate),
                    "certification_rate" => await GetCertificationRateChartAsync(startDate, endDate),
                    "candidate_pipeline" => await GetCandidatePipelineChartAsync(startDate, endDate),
                    "revenue_trend" => await GetRevenueTrendChartAsync(startDate, endDate),
                    _ => new List<object>()
                };

                return ApiResponse<IEnumerable<object>>.SuccessResponse(chartData, "Chart data retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<object>>.ErrorResponse($"Failed to get chart data: {ex.Message}");
            }
        }

        private async Task<decimal> GetCenterAverageScoreAsync(Guid centerId, DateTime startDate, DateTime endDate)
        {
            var appointments = (await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate))
                .Where(a => a.TrainingCenterId == centerId)
                .ToList();

            var scores = new List<decimal>();
            foreach (var app in appointments)
            {
                var assessment = await _unitOfWork.Assessments.GetByAppointmentAsync(app.Id);
                if (assessment?.Score.HasValue == true)
                    scores.Add(assessment.Score.Value);
            }

            return scores.Any() ? Math.Round(scores.Average(), 2) : 0;
        }

        private async Task<TrainingCenter> GetCenterByUserIdAsync(Guid userId)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null) return null;

            var centers = await _unitOfWork.TrainingCenters.FindAsync(c =>
                c.Email == user.Email || c.ContactPhone == user.PhoneNumber);
            return centers.FirstOrDefault();
        }

        private async Task<IEnumerable<object>> GetAppointmentsByDateChartAsync(DateTime startDate, DateTime endDate)
        {
            var appointments = await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate);

            var grouped = appointments
                .GroupBy(a => a.AppointmentDate.Date)
                .Select(g => new
                {
                    Date = g.Key.ToString("yyyy-MM-dd"),
                    Total = g.Count(),
                    Completed = g.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                    Pending = g.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Pending || a.StatusId == (int)Enums.AppointmentStatus.Booked),
                    Confirmed = g.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Confirmed),
                    Cancelled = g.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Cancelled),
                    Missed = g.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Missed || a.StatusId == (int)Enums.AppointmentStatus.NoShow)
                })
                .OrderBy(x => x.Date);

            return grouped;
        }

        private async Task<IEnumerable<object>> GetAppointmentsByCityChartAsync(DateTime startDate, DateTime endDate)
        {
            var appointments = await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate);
            var centers = await _unitOfWork.TrainingCenters.GetAllAsync();

            var result = appointments
                .Join(centers,
                    a => a.TrainingCenterId,
                    c => c.Id,
                    (a, c) => new { a, c })
                .GroupBy(x => x.c.City)
                .Select(g => new
                {
                    City = g.Key,
                    Count = g.Count(),
                    Completed = g.Count(x => x.a.StatusId == (int)Enums.AppointmentStatus.Completed),
                    Percentage = g.Count() > 0
                        ? Math.Round((decimal)g.Count(x => x.a.StatusId == (int)Enums.AppointmentStatus.Completed) / g.Count() * 100, 2)
                        : 0
                })
                .OrderByDescending(x => x.Count);

            return result;
        }

        private async Task<IEnumerable<object>> GetAppointmentsByStatusChartAsync(DateTime startDate, DateTime endDate)
        {
            var appointments = await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate);

            var grouped = appointments
                .GroupBy(a => a.StatusId)
                .Select(g => new
                {
                    Status = ((Enums.AppointmentStatus)g.Key).ToString(),
                    Count = g.Count(),
                    Color = GetStatusColor(g.Key)
                })
                .OrderByDescending(x => x.Count);

            return grouped;
        }

        private async Task<IEnumerable<object>> GetPaymentsByMethodChartAsync(DateTime startDate, DateTime endDate)
        {
            var appointments = await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate);

            var paidAppointments = appointments
                .Where(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Paid && !string.IsNullOrEmpty(a.PaymentMethod));

            var grouped = paidAppointments
                .GroupBy(a => a.PaymentMethod)
                .Select(g => new
                {
                    Method = g.Key,
                    Count = g.Count(),
                    Amount = g.Sum(a => a.Amount ?? 0),
                    Percentage = paidAppointments.Any()
                        ? Math.Round((decimal)g.Count() / paidAppointments.Count() * 100, 2)
                        : 0
                })
                .OrderByDescending(x => x.Amount);

            return grouped;
        }

        private async Task<IEnumerable<object>> GetCentersByPerformanceChartAsync(DateTime startDate, DateTime endDate)
        {
            var centers = await _unitOfWork.TrainingCenters.GetApprovedCentersAsync();
            var result = new List<object>();

            foreach (var center in centers.Take(10))
            {
                var appointments = (await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate))
                    .Where(a => a.TrainingCenterId == center.Id)
                    .ToList();

                if (appointments.Any())
                {
                    var completed = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed);
                    var successRate = Math.Round((decimal)completed / appointments.Count * 100, 2);
                    var avgScore = await GetCenterAverageScoreAsync(center.Id, startDate, endDate);

                    result.Add(new
                    {
                        Center = center.CenterName,
                        City = center.City,
                        Total = appointments.Count,
                        Completed = completed,
                        SuccessRate = successRate,
                        AverageScore = avgScore,
                        Missed = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Missed || a.StatusId == (int)Enums.AppointmentStatus.NoShow)
                    });
                }
            }

            return result.OrderByDescending(x => x.GetType().GetProperty("SuccessRate")?.GetValue(x));
        }

        private async Task<IEnumerable<object>> GetCertificationRateChartAsync(DateTime startDate, DateTime endDate)
        {
            var months = new List<DateTime>();
            var current = new DateTime(startDate.Year, startDate.Month, 1);

            while (current <= endDate)
            {
                months.Add(current);
                current = current.AddMonths(1);
            }

            var result = new List<object>();

            foreach (var month in months)
            {
                var monthStart = month;
                var monthEnd = month.AddMonths(1).AddDays(-1);

                var appointments = (await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(monthStart, monthEnd)).Count();
                var certificates = (await _unitOfWork.Certificates.FindAsync(c =>
                    c.IssueDate >= monthStart && c.IssueDate <= monthEnd &&
                    c.StatusId == (int)Enums.CertificationStatus.Certified)).Count();

                var rate = appointments > 0 ? Math.Round((decimal)certificates / appointments * 100, 2) : 0;

                result.Add(new
                {
                    Month = month.ToString("MMM yyyy"),
                    Appointments = appointments,
                    Certificates = certificates,
                    Rate = rate
                });
            }

            return result;
        }

        private async Task<IEnumerable<object>> GetCandidatePipelineChartAsync(DateTime startDate, DateTime endDate)
        {
            var appointments = await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate);

            var pipeline = new
            {
                Applied = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Pending),
                Booked = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Booked),
                Confirmed = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Confirmed),
                InTraining = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Confirmed),
                Completed = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                Certified = (await _unitOfWork.Certificates.FindAsync(c =>
                    c.IssueDate >= startDate && c.IssueDate <= endDate &&
                    c.StatusId == (int)Enums.CertificationStatus.Certified)).Count()
            };

            return new List<object> { pipeline };
        }

        private async Task<IEnumerable<object>> GetRevenueTrendChartAsync(DateTime startDate, DateTime endDate)
        {
            var appointments = await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate);
            var paidAppointments = appointments.Where(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Paid);

            var grouped = paidAppointments
                .GroupBy(a => new { a.PaymentDate.Value.Year, a.PaymentDate.Value.Month })
                .Select(g => new
                {
                    Period = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy"),
                    Revenue = g.Sum(a => a.Amount ?? 0),
                    Count = g.Count()
                })
                .OrderBy(x => x.Period);

            return grouped;
        }

        private string GetStatusColor(int statusId)
        {
            return statusId switch
            {
                (int)Enums.AppointmentStatus.Completed => "#28a745",
                (int)Enums.AppointmentStatus.Confirmed => "#17a2b8",
                (int)Enums.AppointmentStatus.Booked => "#007bff",
                (int)Enums.AppointmentStatus.Pending => "#ffc107",
                (int)Enums.AppointmentStatus.Cancelled => "#dc3545",
                (int)Enums.AppointmentStatus.Missed => "#6c757d",
                (int)Enums.AppointmentStatus.NoShow => "#343a40",
                _ => "#6c757d"
            };
        }

        public async Task<ApiResponse<object>> GetStatisticsAsync(int roleId, Guid userId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var startDate = fromDate ?? DateTime.Today.AddMonths(-1);
                var endDate = toDate ?? DateTime.Today;

                object statistics = roleId switch
                {
                    (int)Enums.UserRole.Citizen => await GetCitizenStatisticsAsync(userId, startDate, endDate),
                    (int)Enums.UserRole.TrainingCenter => await GetTrainingCenterStatisticsAsync(userId, startDate, endDate),
                    (int)Enums.UserRole.Ministry => await GetMinistryStatisticsAsync(startDate, endDate),
                    (int)Enums.UserRole.SuperAdmin => await GetSuperAdminStatisticsAsync(startDate, endDate),
                    (int)Enums.UserRole.OEP => await GetOEPStatisticsAsync(userId, startDate, endDate),
                    _ => new { Error = "Invalid role" }
                };

                return ApiResponse<object>.SuccessResponse(statistics, "Statistics retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<object>.ErrorResponse($"Failed to get statistics: {ex.Message}");
            }
        }

        private async Task<object> GetCitizenStatisticsAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            var appointments = (await _unitOfWork.Appointments.GetUserAppointmentsAsync(userId))
                .Where(a => a.CreatedAt >= startDate && a.CreatedAt <= endDate)
                .ToList();

            var certificates = await _unitOfWork.Certificates.GetUserCertificatesAsync(userId);
            var activeAppointment = appointments.FirstOrDefault(a =>
                a.StatusId == (int)Enums.AppointmentStatus.Confirmed ||
                a.StatusId == (int)Enums.AppointmentStatus.Booked ||
                a.StatusId == (int)Enums.AppointmentStatus.Pending);

            var trainingProgress = activeAppointment != null
                ? await _unitOfWork.TrainingProgress.GetOverallProgressAsync(activeAppointment.Id)
                : 0;

            return new
            {
                TotalAppointments = appointments.Count,
                CompletedAppointments = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                PendingAppointments = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Pending ||
                                                            a.StatusId == (int)Enums.AppointmentStatus.Booked ||
                                                            a.StatusId == (int)Enums.AppointmentStatus.Confirmed),
                CancelledAppointments = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Cancelled),
                MissedAppointments = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Missed ||
                                                           a.StatusId == (int)Enums.AppointmentStatus.NoShow),
                TotalCertificates = certificates.Count(),
                TrainingProgress = trainingProgress,
                HasActiveAppointment = activeAppointment != null,
                NextAppointment = activeAppointment != null
                    ? new
                    {
                        AppointmentNumber = activeAppointment.AppointmentNumber,
                        Date = activeAppointment.AppointmentDate,
                        Time = activeAppointment.AppointmentTime,
                        Status = ((Enums.AppointmentStatus)activeAppointment.StatusId).ToString()
                    }
                    : null
            };
        }

        private async Task<object> GetTrainingCenterStatisticsAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            var center = await GetCenterByUserIdAsync(userId);
            if (center == null)
                return new { Error = "Center not found" };

            var appointments = (await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate))
                .Where(a => a.TrainingCenterId == center.Id)
                .ToList();

            var today = DateTime.Today;
            var todayAppointments = appointments.Where(a => a.AppointmentDate.Date == today).ToList();
            var upcomingAppointments = appointments.Where(a => a.AppointmentDate > today).ToList();

            var completedCount = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed);
            var missedCount = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Missed ||
                                                     a.StatusId == (int)Enums.AppointmentStatus.NoShow);

            return new
            {
                CenterId = center.Id,
                CenterName = center.CenterName,
                City = center.City,
                TotalAppointments = appointments.Count,
                TodayAppointments = todayAppointments.Count,
                UpcomingAppointments = upcomingAppointments.Count,
                CompletedAppointments = completedCount,
                MissedAppointments = missedCount,
                SuccessRate = appointments.Any()
                    ? Math.Round((decimal)completedCount / appointments.Count * 100, 2)
                    : 0,
                AvailableSlots = Math.Max(0, center.DailyQuota - center.CurrentAllocation),
                DailyQuota = center.DailyQuota,
                CurrentAllocation = center.CurrentAllocation,
                CapacityUtilization = Math.Round((decimal)center.CurrentAllocation / center.DailyQuota * 100, 2)
            };
        }

        private async Task<object> GetMinistryStatisticsAsync(DateTime startDate, DateTime endDate)
        {
            var centers = await _unitOfWork.TrainingCenters.GetAllAsync();
            var activeCenters = centers.Where(c => c.IsActive && c.IsApproved).ToList();
            var pendingCenters = centers.Where(c => c.IsActive && !c.IsApproved).ToList();

            var appointments = (await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate)).ToList();
            var certificates = (await _unitOfWork.Certificates.FindAsync(c =>
                c.IssueDate >= startDate && c.IssueDate <= endDate)).ToList();

            var cityStats = activeCenters
                .GroupBy(c => c.City)
                .Select(g => new
                {
                    City = g.Key,
                    CenterCount = g.Count(),
                    TotalCapacity = g.Sum(c => c.DailyQuota)
                })
                .ToList();

            return new
            {
                TotalCenters = centers.Count(),
                ActiveCenters = activeCenters.Count,
                PendingApprovalCenters = pendingCenters.Count,
                InactiveCenters = centers.Count(c => !c.IsActive),
                TotalCandidates = appointments.Count,
                CompletedCandidates = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                CertifiedCandidates = certificates.Count(c => c.StatusId == (int)Enums.CertificationStatus.Certified),
                CertificationRate = appointments.Any()
                    ? Math.Round((decimal)certificates.Count / appointments.Count * 100, 2)
                    : 0,
                Cities = cityStats,
                UniqueCities = activeCenters.Select(c => c.City).Distinct().Count()
            };
        }

        private async Task<object> GetSuperAdminStatisticsAsync(DateTime startDate, DateTime endDate)
        {
            var appointments = (await _unitOfWork.Appointments.GetAppointmentsByDateRangeAsync(startDate, endDate)).ToList();
            var users = await _unitOfWork.Users.GetAllAsync();
            var centers = await _unitOfWork.TrainingCenters.GetAllAsync();
            var oeps = await _unitOfWork.OEPs.GetAllAsync();
            var certificates = await _unitOfWork.Certificates.FindAsync(c =>
                c.IssueDate >= startDate && c.IssueDate <= endDate);

            var revenue = appointments
                .Where(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Paid)
                .Sum(a => a.Amount ?? 0);

            var ghostCandidates = appointments
                .Where(a => a.PaymentStatusId == (int)Enums.PaymentStatus.Paid &&
                           (a.StatusId == (int)Enums.AppointmentStatus.Missed ||
                            a.StatusId == (int)Enums.AppointmentStatus.NoShow))
                .ToList();

            var roleBreakdown = users
                .Where(u => u.IsActive)
                .GroupBy(u => u.RoleId)
                .Select(g => new
                {
                    Role = ((Enums.UserRole)g.Key).ToString(),
                    Count = g.Count()
                })
                .ToList();

            return new
            {
                TotalUsers = users.Count(u => u.IsActive),
                ActiveUsers = users.Count(u => u.IsActive && u.LastLogin.HasValue && u.LastLogin > DateTime.Today.AddDays(-30)),
                RoleBreakdown = roleBreakdown,
                TotalCenters = centers.Count(c => c.IsActive),
                PendingApprovalCenters = centers.Count(c => c.IsActive && !c.IsApproved),
                TotalOEPs = oeps.Count(o => o.IsActive),
                TotalAppointments = appointments.Count,
                ConfirmedAppointments = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Confirmed),
                CompletedAppointments = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                CancelledAppointments = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Cancelled),
                MissedAppointments = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Missed ||
                                                           a.StatusId == (int)Enums.AppointmentStatus.NoShow),
                TotalRevenue = revenue,
                GhostCandidates = ghostCandidates.Count,
                GhostRevenue = ghostCandidates.Sum(a => a.Amount ?? 0),
                TotalCertificates = certificates.Count(),
                AverageAppointmentValue = appointments.Where(a => a.Amount.HasValue).Any()
                    ? Math.Round(appointments.Where(a => a.Amount.HasValue).Average(a => a.Amount.Value), 2)
                    : 0
            };
        }

        private async Task<object> GetOEPStatisticsAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            var oep = await _unitOfWork.OEPs.GetByUserIdAsync(userId);
            if (oep == null)
                return new { Error = "OEP not found" };

            var appointments = (await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oep.Id, startDate, endDate)).ToList();

            var certificates = new List<Certificate>();
            foreach (var app in appointments)
            {
                var cert = await _unitOfWork.Certificates.GetCertificateByAppointmentAsync(app.Id);
                if (cert != null)
                    certificates.Add(cert);
            }

            var monthlyGrowth = await CalculateMonthlyGrowthAsync(oep.Id, startDate, endDate);
            var averageCompletionTime = await CalculateAverageCompletionTimeAsync(oep.Id, startDate, endDate);

            return new
            {
                OEPId = oep.Id,
                OrganizationName = oep.OrganizationName,
                LicenseNumber = oep.LicenseNumber,
                TotalCandidates = appointments.Count,
                ActiveCandidates = appointments.Count(a =>
                    a.StatusId == (int)Enums.AppointmentStatus.Pending ||
                    a.StatusId == (int)Enums.AppointmentStatus.Booked ||
                    a.StatusId == (int)Enums.AppointmentStatus.Confirmed),
                CompletedCandidates = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                CertifiedCandidates = certificates.Count(c => c.StatusId == (int)Enums.CertificationStatus.Certified),
                FailedCandidates = appointments.Count(a =>
                    a.StatusId == (int)Enums.AppointmentStatus.Missed ||
                    a.StatusId == (int)Enums.AppointmentStatus.NoShow),
                SuccessRate = appointments.Any()
                    ? Math.Round((decimal)appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed) / appointments.Count * 100, 2)
                    : 0,
                CertificationRate = appointments.Any()
                    ? Math.Round((decimal)certificates.Count(c => c.StatusId == (int)Enums.CertificationStatus.Certified) / appointments.Count * 100, 2)
                    : 0,
                MonthlyGrowth = monthlyGrowth,
                AverageCompletionTimeDays = averageCompletionTime
            };
        }

        private async Task<decimal> CalculateMonthlyGrowthAsync(Guid oepId, DateTime startDate, DateTime endDate)
        {
            var previousMonthStart = startDate.AddMonths(-1);
            var previousMonthEnd = startDate.AddDays(-1);

            var currentAppointments = (await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oepId, startDate, endDate)).Count();
            var previousAppointments = (await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oepId, previousMonthStart, previousMonthEnd)).Count();

            if (previousAppointments == 0) return currentAppointments > 0 ? 100 : 0;

            return Math.Round(((decimal)(currentAppointments - previousAppointments) / previousAppointments) * 100, 2);
        }

        private async Task<decimal> CalculateAverageCompletionTimeAsync(Guid oepId, DateTime startDate, DateTime endDate)
        {
            var appointments = await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oepId, startDate, endDate);

            var completedAppointments = appointments
                .Where(a => a.StatusId == (int)Enums.AppointmentStatus.Completed && a.AppointmentDate != null && a.CreatedAt != null)
                .Select(a => (a.AppointmentDate.Date - a.CreatedAt.Date).Days)
                .ToList();

            if (!completedAppointments.Any()) return 0;

            return (decimal)Math.Round(completedAppointments.Average(), 2);
        }
    }
}