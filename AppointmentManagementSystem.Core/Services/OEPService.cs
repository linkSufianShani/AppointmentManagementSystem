// AppointmentManagementSystem.Core/Services/OEPService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class OEPService : IOEPService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuthService _authService;
        private readonly IAppointmentService _appointmentService;
        private readonly INotificationService _notificationService;
        private readonly IAuditService _auditService;

        public OEPService(
            IUnitOfWork unitOfWork,
            IAuthService authService,
            IAppointmentService appointmentService,
            INotificationService notificationService,
            IAuditService auditService)
        {
            _unitOfWork = unitOfWork;
            _authService = authService;
            _appointmentService = appointmentService;
            _notificationService = notificationService;
            _auditService = auditService;
        }

        public async Task<ApiResponse<OEPDto>> RegisterOEPAsync(OEPDto request, Guid userId)
        {
            try
            {
                // Check if license number already exists
                var existingOEP = await _unitOfWork.OEPs.GetByLicenseNumberAsync(request.LicenseNumber);
                if (existingOEP != null)
                    return ApiResponse<OEPDto>.ErrorResponse("License number already registered");

                // Get user
                var user = await _unitOfWork.Users.GetByIdAsync(userId);
                if (user == null)
                    return ApiResponse<OEPDto>.ErrorResponse("User not found");

                // Create OEP record
                var oep = new OEP
                {
                    Id = Guid.NewGuid(),
                    LicenseNumber = request.LicenseNumber,
                    OrganizationName = request.OrganizationName,
                    ContactPerson = request.ContactPerson,
                    ContactPhone = request.ContactPhone,
                    Email = request.Email,
                    Address = request.Address,
                    IsActive = true,
                    IsGovernmentLicensed = true,
                    CreatedAt = DateTime.UtcNow,
                    UserId = userId
                };

                await _unitOfWork.OEPs.AddAsync(oep);
                await _unitOfWork.CompleteAsync();

                // Log audit
                await _auditService.LogActionAsync(
                    userId,
                    "OEP Registered",
                    "OEP",
                    oep.Id,
                    null,
                    $"OEP {oep.OrganizationName} registered with license {oep.LicenseNumber}");

                var oepDto = MapToOEPDto(oep);
                return ApiResponse<OEPDto>.SuccessResponse(oepDto, "OEP registered successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<OEPDto>.ErrorResponse($"Failed to register OEP: {ex.Message}");
            }
        }

        public async Task<ApiResponse<OEPDto>> UpdateOEPAsync(Guid oepId, OEPDto request)
        {
            try
            {
                var oep = await _unitOfWork.OEPs.GetByIdAsync(oepId);
                if (oep == null || !oep.IsActive)
                    return ApiResponse<OEPDto>.ErrorResponse("OEP not found");

                // Check if license number is being changed and if it already exists
                if (oep.LicenseNumber != request.LicenseNumber)
                {
                    var existingOEP = await _unitOfWork.OEPs.GetByLicenseNumberAsync(request.LicenseNumber);
                    if (existingOEP != null && existingOEP.Id != oepId)
                        return ApiResponse<OEPDto>.ErrorResponse("License number already exists");
                }

                var oldValues = $"Name: {oep.OrganizationName}, Contact: {oep.ContactPerson}, Phone: {oep.ContactPhone}";

                // Update OEP details
                oep.LicenseNumber = request.LicenseNumber;
                oep.OrganizationName = request.OrganizationName;
                oep.ContactPerson = request.ContactPerson;
                oep.ContactPhone = request.ContactPhone;
                oep.Email = request.Email;
                oep.Address = request.Address;

                await _unitOfWork.OEPs.UpdateAsync(oep);
                await _unitOfWork.CompleteAsync();

                // Log audit
                var newValues = $"Name: {oep.OrganizationName}, Contact: {oep.ContactPerson}, Phone: {oep.ContactPhone}";
                await _auditService.LogActionAsync(
                    null,
                    "OEP Updated",
                    "OEP",
                    oep.Id,
                    oldValues,
                    newValues);

                var oepDto = MapToOEPDto(oep);
                return ApiResponse<OEPDto>.SuccessResponse(oepDto, "OEP updated successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<OEPDto>.ErrorResponse($"Failed to update OEP: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> BulkUploadCandidatesAsync(BulkUploadRequest request)
        {
            try
            {
                var oep = await _unitOfWork.OEPs.GetByIdAsync(request.OEPId);
                if (oep == null || !oep.IsActive)
                    return ApiResponse<bool>.ErrorResponse("OEP not found");

                var results = new List<CandidateUploadResult>();
                int successCount = 0;
                int errorCount = 0;

                foreach (var candidate in request.Candidates)
                {
                    try
                    {
                        // Check if user already exists
                        var existingUser = await _unitOfWork.Users.GetByCNICAsync(candidate.CNIC);
                        if (existingUser != null)
                        {
                            results.Add(new CandidateUploadResult
                            {
                                CNIC = candidate.CNIC,
                                Success = false,
                                Message = "CNIC already registered"
                            });
                            errorCount++;
                            continue;
                        }

                        // Check if phone number already exists
                        var existingPhone = await _unitOfWork.Users.GetByPhoneNumberAsync(candidate.PhoneNumber);
                        if (existingPhone != null)
                        {
                            results.Add(new CandidateUploadResult
                            {
                                CNIC = candidate.CNIC,
                                Success = false,
                                Message = "Phone number already registered"
                            });
                            errorCount++;
                            continue;
                        }

                        // Create user account
                        var user = new User
                        {
                            Id = Guid.NewGuid(),
                            CNIC = candidate.CNIC,
                            FullName = candidate.FullName,
                            PhoneNumber = candidate.PhoneNumber,
                            Email = candidate.Email,
                            RoleId = (int)Enums.UserRole.Citizen,
                            IsActive = true,
                            CreatedAt = DateTime.UtcNow
                        };

                        // Generate temporary password
                        var tempPassword = GenerateTempPassword();
                        // In a real implementation, you would hash the password
                        // user.PasswordHash = HashPassword(tempPassword);

                        await _unitOfWork.Users.AddAsync(user);
                        successCount++;

                        results.Add(new CandidateUploadResult
                        {
                            CNIC = candidate.CNIC,
                            Success = true,
                            Message = "Account created successfully",
                            UserId = user.Id,
                            TempPassword = tempPassword
                        });

                        // Send notification
                        await _notificationService.SendSMSAsync(
                            candidate.PhoneNumber,
                            $"Your account has been created by {oep.OrganizationName}. Your CNIC: {candidate.CNIC}. Please use OTP for login.");

                    }
                    catch (Exception ex)
                    {
                        results.Add(new CandidateUploadResult
                        {
                            CNIC = candidate.CNIC,
                            Success = false,
                            Message = $"Error: {ex.Message}"
                        });
                        errorCount++;
                    }
                }

                await _unitOfWork.CompleteAsync();

                // Log audit
                await _auditService.LogActionAsync(
                    oep.UserId,
                    "Bulk Upload Candidates",
                    "OEP",
                    oep.Id,
                    null,
                    $"Uploaded {request.Candidates.Count} candidates. Success: {successCount}, Errors: {errorCount}");

                return ApiResponse<bool>.SuccessResponse(true, $"Bulk upload completed. Success: {successCount}, Errors: {errorCount}");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to bulk upload candidates: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<AppointmentDto>>> BulkBookAppointmentsAsync(List<Guid> candidateIds, DateTime preferredDate)
        {
            try
            {
                var appointments = new List<AppointmentDto>();
                var errors = new List<string>();

                foreach (var candidateId in candidateIds)
                {
                    try
                    {
                        var user = await _unitOfWork.Users.GetByIdAsync(candidateId);
                        if (user == null)
                        {
                            errors.Add($"User not found: {candidateId}");
                            continue;
                        }

                        // Check if user already has active appointment
                        if (await _unitOfWork.Appointments.HasActiveAppointmentAsync(candidateId))
                        {
                            errors.Add($"User already has active appointment: {user.CNIC}");
                            continue;
                        }

                        // Get user's city from profile or use default
                        var city = "Lahore"; // Default city, should come from user profile

                        // Create appointment request
                        var appointmentRequest = new CreateAppointmentRequest
                        {
                            CNIC = user.CNIC,
                            PreferredDate = preferredDate,
                            City = city,
                            IsRetake = false
                        };

                        // Create appointment
                        var result = await _appointmentService.CreateAppointmentAsync(appointmentRequest, candidateId);
                        if (result.Success)
                        {
                            appointments.Add(result.Data);
                        }
                        else
                        {
                            errors.Add($"Failed to create appointment for {user.CNIC}: {result.Message}");
                        }
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"Error for candidate {candidateId}: {ex.Message}");
                    }
                }

                // Log audit
                var oepId = await GetOEPIdByUserId(candidateIds.FirstOrDefault());
                if (oepId.HasValue)
                {
                    await _auditService.LogActionAsync(
                        null,
                        "Bulk Book Appointments",
                        "OEP",
                        oepId.Value,
                        null,
                        $"Booked {appointments.Count} appointments, Errors: {errors.Count}");
                }

                return ApiResponse<IEnumerable<AppointmentDto>>.SuccessResponse(
                    appointments,
                    $"Bulk booking completed. Success: {appointments.Count}, Errors: {errors.Count}");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<AppointmentDto>>.ErrorResponse($"Failed to bulk book appointments: {ex.Message}");
            }
        }

        public async Task<ApiResponse<OEPDashboardDto>> GetOEPDashboardAsync(Guid oepId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var oep = await _unitOfWork.OEPs.GetByIdAsync(oepId);
                if (oep == null || !oep.IsActive)
                    return ApiResponse<OEPDashboardDto>.ErrorResponse("OEP not found");

                var startDate = fromDate ?? DateTime.Today.AddMonths(-1);
                var endDate = toDate ?? DateTime.Today;
                var year = endDate.Year;

                // Get OEP appointments within date range
                var appointments = (await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oepId, startDate, endDate))
                    .ToList();

                // Get certificates for these appointments
                var certificates = new List<Certificate>();
                foreach (var appointment in appointments)
                {
                    var cert = await _unitOfWork.Certificates.GetCertificateByAppointmentAsync(appointment.Id);
                    if (cert != null)
                        certificates.Add(cert);
                }

                // Get monthly reports - FIXED: Get data from ApiResponse
                var monthlyReportsResult = await GetMonthlyReportsAsync(oepId, year);
                var monthlyReports = monthlyReportsResult.Success ? monthlyReportsResult.Data.ToList() : new List<MonthlyReportDto>();

                var dashboard = new OEPDashboardDto
                {
                    OEPId = oep.Id,
                    OrganizationName = oep.OrganizationName,
                    TotalCandidates = appointments.Count,
                    PendingCandidates = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Pending ||
                                                               a.StatusId == (int)Enums.AppointmentStatus.Booked),
                    CompletedCandidates = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                    CertifiedCandidates = certificates.Count(c => c.StatusId == (int)Enums.CertificationStatus.Certified),
                    FailedCandidates = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Missed ||
                                                              a.StatusId == (int)Enums.AppointmentStatus.NoShow),
                    MonthlyReports = monthlyReports
                };

                return ApiResponse<OEPDashboardDto>.SuccessResponse(dashboard, "OEP dashboard retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<OEPDashboardDto>.ErrorResponse($"Failed to get OEP dashboard: {ex.Message}");
            }
        }
        public async Task<ApiResponse<IEnumerable<CandidateUploadDto>>> GetOEPCandidatesAsync(Guid oepId, string status = null)
        {
            try
            {
                var appointments = await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oepId);
                var candidates = new List<CandidateUploadDto>();

                foreach (var appointment in appointments)
                {
                    var user = await _unitOfWork.Users.GetByIdAsync(appointment.UserId);
                    if (user == null) continue;

                    // Filter by status if provided
                    if (!string.IsNullOrEmpty(status))
                    {
                        var appointmentStatus = ((Enums.AppointmentStatus)appointment.StatusId).ToString();
                        if (!appointmentStatus.Equals(status, StringComparison.OrdinalIgnoreCase))
                            continue;
                    }

                    candidates.Add(new CandidateUploadDto
                    {
                        CNIC = user.CNIC,
                        FullName = user.FullName,
                        PhoneNumber = user.PhoneNumber,
                        Email = user.Email,
                        City = (await _unitOfWork.TrainingCenters.GetByIdAsync(appointment.TrainingCenterId))?.City,
                        IsRetake = appointment.IsRetake
                    });
                }

                return ApiResponse<IEnumerable<CandidateUploadDto>>.SuccessResponse(candidates, "Candidates retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<CandidateUploadDto>>.ErrorResponse($"Failed to get OEP candidates: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<CertificateDto>>> GetOEPCertificatesAsync(Guid oepId)
        {
            try
            {
                var appointments = await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oepId);
                var certificates = new List<CertificateDto>();

                foreach (var appointment in appointments)
                {
                    var cert = await _unitOfWork.Certificates.GetCertificateByAppointmentAsync(appointment.Id);
                    if (cert != null)
                    {
                        var user = await _unitOfWork.Users.GetByIdAsync(cert.UserId);
                        var center = await _unitOfWork.TrainingCenters.GetByIdAsync(cert.TrainingCenterId);

                        certificates.Add(new CertificateDto
                        {
                            Id = cert.Id,
                            CertificateNumber = cert.CertificateNumber,
                            UserName = user?.FullName,
                            UserCNIC = user?.CNIC,
                            TrainingCenterName = center?.CenterName,
                            IssueDate = cert.IssueDate,
                            ExpiryDate = cert.ExpiryDate,
                            QRCodeUrl = cert.QRCodeUrl,
                            CertificateUrl = cert.CertificateUrl,
                            Status = ((Enums.CertificationStatus)cert.StatusId).ToString(),
                            IsVerified = cert.VerifiedBy.HasValue
                        });
                    }
                }

                return ApiResponse<IEnumerable<CertificateDto>>.SuccessResponse(certificates, "Certificates retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<CertificateDto>>.ErrorResponse($"Failed to get OEP certificates: {ex.Message}");
            }
        }

        public async Task<ApiResponse<OEPDto>> GetOEPByIdAsync(Guid oepId)
        {
            try
            {
                var oep = await _unitOfWork.OEPs.GetByIdAsync(oepId);
                if (oep == null || !oep.IsActive)
                    return ApiResponse<OEPDto>.ErrorResponse("OEP not found");

                var oepDto = MapToOEPDto(oep);
                oepDto.TotalCandidates = await _unitOfWork.OEPs.GetCandidateCountAsync(oepId);

                return ApiResponse<OEPDto>.SuccessResponse(oepDto, "OEP retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<OEPDto>.ErrorResponse($"Failed to get OEP: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<MonthlyReportDto>>> GetMonthlyReportsAsync(Guid oepId, int year)
        {
            try
            {
                var reports = new List<MonthlyReportDto>();

                for (int month = 1; month <= 12; month++)
                {
                    var startDate = new DateTime(year, month, 1);
                    var endDate = startDate.AddMonths(1).AddDays(-1);

                    var appointments = (await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oepId, startDate, endDate))
                        .ToList();

                    var report = new MonthlyReportDto
                    {
                        Month = startDate.ToString("MMMM"),
                        Year = year,
                        TotalBookings = appointments.Count,
                        Completed = appointments.Count(a => a.StatusId == (int)Enums.AppointmentStatus.Completed),
                        Certified = await GetMonthlyCertifiedCountAsync(oepId, month, year)
                    };

                    reports.Add(report);
                }

                // FIXED: Return IEnumerable<MonthlyReportDto> instead of List<MonthlyReportDto>
                return ApiResponse<IEnumerable<MonthlyReportDto>>.SuccessResponse(reports, "Monthly reports retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<MonthlyReportDto>>.ErrorResponse($"Failed to get monthly reports: {ex.Message}");
            }
        }
        private async Task<int> GetCertifiedCountAsync(Guid oepId)
        {
            var appointments = await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oepId);
            var certifiedCount = 0;

            foreach (var appointment in appointments)
            {
                var cert = await _unitOfWork.Certificates.GetCertificateByAppointmentAsync(appointment.Id);
                if (cert != null && cert.StatusId == (int)Enums.CertificationStatus.Certified)
                    certifiedCount++;
            }

            return certifiedCount;
        }

        private async Task<int> GetMonthlyCertifiedCountAsync(Guid oepId, int month, int year)
        {
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var appointments = await _unitOfWork.OEPs.GetOEPAppointmentsAsync(oepId, startDate, endDate);
            var certifiedCount = 0;

            foreach (var appointment in appointments)
            {
                var cert = await _unitOfWork.Certificates.GetCertificateByAppointmentAsync(appointment.Id);
                if (cert != null && cert.StatusId == (int)Enums.CertificationStatus.Certified)
                    certifiedCount++;
            }

            return certifiedCount;
        }

        private async Task<Guid?> GetOEPIdByUserId(Guid userId)
        {
            var oep = await _unitOfWork.OEPs.GetByUserIdAsync(userId);
            return oep?.Id;
        }

        private string GenerateTempPassword()
        {
            var random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            return new string(Enumerable.Repeat(chars, 8)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        private OEPDto MapToOEPDto(OEP oep)
        {
            return new OEPDto
            {
                Id = oep.Id,
                LicenseNumber = oep.LicenseNumber,
                OrganizationName = oep.OrganizationName,
                ContactPerson = oep.ContactPerson,
                ContactPhone = oep.ContactPhone,
                Email = oep.Email
            };
        }

        private class CandidateUploadResult
        {
            public string CNIC { get; set; }
            public bool Success { get; set; }
            public string Message { get; set; }
            public Guid? UserId { get; set; }
            public string TempPassword { get; set; }
        }
    }
}