// AppointmentManagementSystem.Core/Services/CertificateService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using QRCoder;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Services
{
    public class CertificateService : ICertificateService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;
        private readonly INADRAIntegrationService _nadraService;

        public CertificateService(
            IUnitOfWork unitOfWork,
            IAuditService auditService,
            INADRAIntegrationService nadraService)
        {
            _unitOfWork = unitOfWork;
            _auditService = auditService;
            _nadraService = nadraService;
        }

        public async Task<ApiResponse<CertificateDto>> GenerateCertificateAsync(GenerateCertificateRequest request)
        {
            try
            {
                // Check if certificate already exists for this appointment
                var existingCert = await _unitOfWork.Certificates.GetCertificateByAppointmentAsync(request.AppointmentId);
                if (existingCert != null)
                    return ApiResponse<CertificateDto>.ErrorResponse("Certificate already exists for this appointment");

                // Validate appointment
                var appointment = await _unitOfWork.Appointments.GetByIdAsync(request.AppointmentId);
                if (appointment == null || appointment.StatusId != (int)Enums.AppointmentStatus.Completed)
                    return ApiResponse<CertificateDto>.ErrorResponse("Appointment not found or not completed");

                // Validate user
                var user = await _unitOfWork.Users.GetByIdAsync(request.UserId);
                if (user == null || user.Id != appointment.UserId)
                    return ApiResponse<CertificateDto>.ErrorResponse("Invalid user");

                // Validate training center
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(request.TrainingCenterId);
                if (center == null || center.Id != appointment.TrainingCenterId)
                    return ApiResponse<CertificateDto>.ErrorResponse("Invalid training center");

                // Check if assessment was passed
                var hasPassed = await _unitOfWork.Assessments.HasPassedAssessmentAsync(request.AppointmentId);
                if (!hasPassed)
                    return ApiResponse<CertificateDto>.ErrorResponse("Assessment must be passed before certificate generation");

                // Generate certificate number
                var certificateNumber = GenerateCertificateNumber();

                // Generate QR code
                var qrCodeUrl = await GenerateQRCodeAsync(certificateNumber, user.CNIC);

                // Create certificate
                var certificate = new Certificate
                {
                    Id = Guid.NewGuid(),
                    CertificateNumber = certificateNumber,
                    AppointmentId = request.AppointmentId,
                    UserId = request.UserId,
                    TrainingCenterId = request.TrainingCenterId,
                    IssueDate = DateTime.UtcNow,
                    ExpiryDate = request.ExpiryDate ?? DateTime.UtcNow.AddYears(1),
                    QRCodeUrl = qrCodeUrl,
                    CertificateUrl = $"/api/certificates/download/{certificateNumber}",
                    StatusId = (int)Enums.CertificationStatus.Certified,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Certificates.AddAsync(certificate);
                await _unitOfWork.CompleteAsync();

                // Log audit
                await _auditService.LogActionAsync(
                    null,
                    "Certificate Generated",
                    "Certificate",
                    certificate.Id,
                    null,
                    $"Certificate {certificateNumber} generated for {user.FullName}");

                var certificateDto = MapToCertificateDto(certificate, user, center);
                return ApiResponse<CertificateDto>.SuccessResponse(certificateDto, "Certificate generated successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<CertificateDto>.ErrorResponse($"Failed to generate certificate: {ex.Message}");
            }
        }

        public async Task<ApiResponse<CertificateDto>> GetCertificateByIdAsync(Guid certificateId)
        {
            try
            {
                var certificate = await _unitOfWork.Certificates.GetByIdAsync(certificateId);
                if (certificate == null)
                    return ApiResponse<CertificateDto>.ErrorResponse("Certificate not found");

                var user = await _unitOfWork.Users.GetByIdAsync(certificate.UserId);
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(certificate.TrainingCenterId);

                var certificateDto = MapToCertificateDto(certificate, user, center);
                return ApiResponse<CertificateDto>.SuccessResponse(certificateDto, "Certificate retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<CertificateDto>.ErrorResponse($"Failed to get certificate: {ex.Message}");
            }
        }

        public async Task<ApiResponse<CertificateDto>> GetCertificateByNumberAsync(string certificateNumber)
        {
            try
            {
                var certificate = await _unitOfWork.Certificates.GetByCertificateNumberAsync(certificateNumber);
                if (certificate == null)
                    return ApiResponse<CertificateDto>.ErrorResponse("Certificate not found");

                var user = await _unitOfWork.Users.GetByIdAsync(certificate.UserId);
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(certificate.TrainingCenterId);

                var certificateDto = MapToCertificateDto(certificate, user, center);
                return ApiResponse<CertificateDto>.SuccessResponse(certificateDto, "Certificate retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<CertificateDto>.ErrorResponse($"Failed to get certificate: {ex.Message}");
            }
        }

        public async Task<ApiResponse<VerifyCertificateResponse>> VerifyCertificateAsync(VerifyCertificateRequest request)
        {
            try
            {
                var certificate = await _unitOfWork.Certificates.GetByCertificateNumberAsync(request.CertificateNumber);
                if (certificate == null)
                {
                    return ApiResponse<VerifyCertificateResponse>.SuccessResponse(
                        new VerifyCertificateResponse
                        {
                            IsValid = false,
                            Message = "Certificate not found"
                        },
                        "Certificate verification completed");
                }

                var user = await _unitOfWork.Users.GetByIdAsync(certificate.UserId);
                if (user == null || user.CNIC != request.CNIC)
                {
                    return ApiResponse<VerifyCertificateResponse>.SuccessResponse(
                        new VerifyCertificateResponse
                        {
                            IsValid = false,
                            Message = "Certificate does not belong to this CNIC"
                        },
                        "Certificate verification completed");
                }

                // Check if certificate is expired
                if (certificate.ExpiryDate.HasValue && certificate.ExpiryDate < DateTime.UtcNow)
                {
                    return ApiResponse<VerifyCertificateResponse>.SuccessResponse(
                        new VerifyCertificateResponse
                        {
                            IsValid = false,
                            Message = "Certificate has expired",
                            Certificate = MapToCertificateDto(certificate, user,
                                await _unitOfWork.TrainingCenters.GetByIdAsync(certificate.TrainingCenterId))
                        },
                        "Certificate verification completed");
                }

                // Check certificate status
                if (certificate.StatusId != (int)Enums.CertificationStatus.Certified)
                {
                    return ApiResponse<VerifyCertificateResponse>.SuccessResponse(
                        new VerifyCertificateResponse
                        {
                            IsValid = false,
                            Message = "Certificate is not certified",
                            Certificate = MapToCertificateDto(certificate, user,
                                await _unitOfWork.TrainingCenters.GetByIdAsync(certificate.TrainingCenterId))
                        },
                        "Certificate verification completed");
                }

                // Verify with NADRA if needed
                var nadraResponse = await _nadraService.VerifyCNICAsync(user.CNIC, user.FullName);
                var isNADRAVerified = nadraResponse?.Success == true;

                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(certificate.TrainingCenterId);
                var certificateDto = MapToCertificateDto(certificate, user, center);

                return ApiResponse<VerifyCertificateResponse>.SuccessResponse(
                    new VerifyCertificateResponse
                    {
                        IsValid = true,
                        Message = isNADRAVerified ?
                            "Certificate verified successfully (NADRA verified)" :
                            "Certificate verified successfully",
                        Certificate = certificateDto,
                        AdditionalData = new
                        {
                            NADRAVerified = isNADRAVerified,
                            VerificationDate = DateTime.UtcNow
                        }
                    },
                    "Certificate verification completed");
            }
            catch (Exception ex)
            {
                return ApiResponse<VerifyCertificateResponse>.ErrorResponse($"Failed to verify certificate: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<CertificateDto>>> GetUserCertificatesAsync(Guid userId)
        {
            try
            {
                var certificates = await _unitOfWork.Certificates.GetUserCertificatesAsync(userId);
                var certificateDtos = new List<CertificateDto>();

                foreach (var certificate in certificates)
                {
                    var user = await _unitOfWork.Users.GetByIdAsync(certificate.UserId);
                    var center = await _unitOfWork.TrainingCenters.GetByIdAsync(certificate.TrainingCenterId);
                    certificateDtos.Add(MapToCertificateDto(certificate, user, center));
                }

                return ApiResponse<IEnumerable<CertificateDto>>.SuccessResponse(certificateDtos, "Certificates retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<CertificateDto>>.ErrorResponse($"Failed to get certificates: {ex.Message}");
            }
        }

        public async Task<ApiResponse<IEnumerable<CertificateDto>>> GetCenterCertificatesAsync(Guid centerId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var certificates = await _unitOfWork.Certificates.GetCenterCertificatesAsync(centerId, fromDate, toDate);
                var certificateDtos = new List<CertificateDto>();

                foreach (var certificate in certificates)
                {
                    var user = await _unitOfWork.Users.GetByIdAsync(certificate.UserId);
                    var center = await _unitOfWork.TrainingCenters.GetByIdAsync(certificate.TrainingCenterId);
                    certificateDtos.Add(MapToCertificateDto(certificate, user, center));
                }

                return ApiResponse<IEnumerable<CertificateDto>>.SuccessResponse(certificateDtos, "Certificates retrieved successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<IEnumerable<CertificateDto>>.ErrorResponse($"Failed to get certificates: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> UpdateCertificateStatusAsync(Guid certificateId, int statusId, Guid verifiedBy)
        {
            try
            {
                var certificate = await _unitOfWork.Certificates.GetByIdAsync(certificateId);
                if (certificate == null)
                    return ApiResponse<bool>.ErrorResponse("Certificate not found");

                var oldStatus = ((Enums.CertificationStatus)certificate.StatusId).ToString();
                certificate.StatusId = statusId;
                certificate.VerifiedBy = verifiedBy;
                certificate.VerifiedAt = DateTime.UtcNow;

                await _unitOfWork.Certificates.UpdateAsync(certificate);
                await _unitOfWork.CompleteAsync();

                // Log audit
                var newStatus = ((Enums.CertificationStatus)statusId).ToString();
                await _auditService.LogActionAsync(
                    verifiedBy,
                    "Certificate Status Updated",
                    "Certificate",
                    certificateId,
                    $"Status: {oldStatus}",
                    $"Status: {newStatus}");

                return ApiResponse<bool>.SuccessResponse(true, "Certificate status updated successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.ErrorResponse($"Failed to update certificate status: {ex.Message}");
            }
        }

        // AppointmentManagementSystem.Core/Services/CertificateService.cs
        // In the GenerateCertificatePDFAsync method, fix this:
        public async Task<byte[]> GenerateCertificatePDFAsync(CertificateDto certificate)
        {
            try
            {
                var htmlContent = $@"
            <html>
            <head>
                <style>
                    body {{ font-family: Arial, sans-serif; margin: 40px; }}
                    .header {{ text-align: center; border-bottom: 2px solid #333; padding-bottom: 20px; }}
                    .content {{ margin: 40px 0; }}
                    .footer {{ text-align: center; border-top: 1px solid #ccc; padding-top: 20px; font-size: 12px; color: #666; }}
                    .certificate-info {{ margin: 20px 0; }}
                    .signature {{ margin-top: 60px; }}
                </style>
            </head>
            <body>
                <div class='header'>
                    <h1>CERTIFICATE OF COMPLETION</h1>
                    <h2>Appointment Management System</h2>
                </div>
                
                <div class='content'>
                    <p>This is to certify that</p>
                    <h3>{certificate.UserName}</h3>
                    <p>CNIC: {certificate.UserCNIC}</p>
                    
                    <div class='certificate-info'>
                        <p>has successfully completed the training program at</p>
                        <h4>{certificate.TrainingCenterName}</h4>
                    </div>
                    
                    <p>Certificate Number: <strong>{certificate.CertificateNumber}</strong></p>
                    <p>Issue Date: {certificate.IssueDate:dd MMMM yyyy}</p>
                    <p>Expiry Date: {certificate.ExpiryDate:dd MMMM yyyy}</p>
                </div>
                
                <div class='signature'>
                    <p>Authorized Signature</p>
                    <p>_________________________</p>
                    <p>Ministry of Training</p>
                </div>
                
                <div class='footer'>
                    <p>This certificate can be verified using QR code or online at our verification portal</p>
                    <p>Certificate ID: {certificate.CertificateNumber}</p>
                </div>
            </body>
            </html>";

                // Convert HTML to PDF (in production use a proper PDF library)
                var bytes = System.Text.Encoding.UTF8.GetBytes(htmlContent);

                // Return the bytes directly, not wrapped in ApiResponse
                return bytes;
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to generate certificate PDF: {ex.Message}");
            }
        }

        // Then in DownloadCertificateAsync method:
        public async Task<ApiResponse<byte[]>> DownloadCertificateAsync(Guid certificateId)
        {
            try
            {
                var certificate = await _unitOfWork.Certificates.GetByIdAsync(certificateId);
                if (certificate == null)
                    return ApiResponse<byte[]>.ErrorResponse("Certificate not found");

                var user = await _unitOfWork.Users.GetByIdAsync(certificate.UserId);
                var center = await _unitOfWork.TrainingCenters.GetByIdAsync(certificate.TrainingCenterId);

                var certificateDto = MapToCertificateDto(certificate, user, center);
                var pdfBytes = await GenerateCertificatePDFAsync(certificateDto); // Fixed: This now returns byte[]

                // Log audit
                await _auditService.LogActionAsync(
                    user?.Id,
                    "Certificate Downloaded",
                    "Certificate",
                    certificateId,
                    null,
                    $"Certificate {certificate.CertificateNumber} downloaded");

                return ApiResponse<byte[]>.SuccessResponse(pdfBytes, "Certificate downloaded successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<byte[]>.ErrorResponse($"Failed to download certificate: {ex.Message}");
            }
        }
        private string GenerateCertificateNumber()
        {
            return $"CERT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}";
        }

        private async Task<string> GenerateQRCodeAsync(string certificateNumber, string cnic)
        {
            try
            {
                var verificationUrl = $"{GetBaseUrl()}/api/certificates/verify/{certificateNumber}?cnic={cnic}";

                using (var qrGenerator = new QRCodeGenerator())
                {
                    var qrCodeData = qrGenerator.CreateQrCode(verificationUrl, QRCodeGenerator.ECCLevel.Q);
                    using (var qrCode = new QRCode(qrCodeData))
                    {
                        using (var qrCodeImage = qrCode.GetGraphic(20))
                        {
                            // Save QR code to file or storage
                            var fileName = $"{certificateNumber}.png";
                            var filePath = Path.Combine("wwwroot", "qrcodes", fileName);

                            Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                            qrCodeImage.Save(filePath, ImageFormat.Png);

                            return $"/qrcodes/{fileName}";
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Return a default URL if QR generation fails
                return $"/api/certificates/verify/{certificateNumber}";
            }
        }

        private string GetBaseUrl()
        {
            // This should come from configuration
            return "https://appointment-system.gov.pk";
        }

        private CertificateDto MapToCertificateDto(Certificate certificate, User user, TrainingCenter center)
        {
            return new CertificateDto
            {
                Id = certificate.Id,
                CertificateNumber = certificate.CertificateNumber,
                UserName = user?.FullName,
                UserCNIC = user?.CNIC,
                TrainingCenterName = center?.CenterName,
                IssueDate = certificate.IssueDate,
                ExpiryDate = certificate.ExpiryDate,
                QRCodeUrl = certificate.QRCodeUrl,
                CertificateUrl = certificate.CertificateUrl,
                Status = ((Enums.CertificationStatus)certificate.StatusId).ToString(),
                IsVerified = certificate.VerifiedBy.HasValue,
                VerifiedAt = certificate.VerifiedAt
            };
        }
    }
}