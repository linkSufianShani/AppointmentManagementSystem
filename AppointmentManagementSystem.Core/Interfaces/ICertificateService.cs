// AppointmentManagementSystem.Core/Interfaces/ICertificateService.cs
using AppointmentManagementSystem.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface ICertificateService
    {
        Task<ApiResponse<CertificateDto>> GenerateCertificateAsync(GenerateCertificateRequest request);
        Task<ApiResponse<CertificateDto>> GetCertificateByIdAsync(Guid certificateId);
        Task<ApiResponse<CertificateDto>> GetCertificateByNumberAsync(string certificateNumber);
        Task<ApiResponse<VerifyCertificateResponse>> VerifyCertificateAsync(VerifyCertificateRequest request);
        Task<ApiResponse<IEnumerable<CertificateDto>>> GetUserCertificatesAsync(Guid userId);
        Task<ApiResponse<IEnumerable<CertificateDto>>> GetCenterCertificatesAsync(Guid centerId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<ApiResponse<bool>> UpdateCertificateStatusAsync(Guid certificateId, int statusId, Guid verifiedBy);
        Task<ApiResponse<byte[]>> DownloadCertificateAsync(Guid certificateId);
        Task<byte[]> GenerateCertificatePDFAsync(CertificateDto certificate);
    }
}