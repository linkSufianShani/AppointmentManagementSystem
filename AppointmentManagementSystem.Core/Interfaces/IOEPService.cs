// AppointmentManagementSystem.Core/Interfaces/IOEPService.cs
using AppointmentManagementSystem.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface IOEPService
    {
        Task<ApiResponse<OEPDto>> RegisterOEPAsync(OEPDto request, Guid userId);
        Task<ApiResponse<OEPDto>> UpdateOEPAsync(Guid oepId, OEPDto request);
        Task<ApiResponse<bool>> BulkUploadCandidatesAsync(BulkUploadRequest request);
        Task<ApiResponse<IEnumerable<AppointmentDto>>> BulkBookAppointmentsAsync(List<Guid> candidateIds, DateTime preferredDate);
        Task<ApiResponse<OEPDashboardDto>> GetOEPDashboardAsync(Guid oepId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<ApiResponse<IEnumerable<CandidateUploadDto>>> GetOEPCandidatesAsync(Guid oepId, string status = null);
        Task<ApiResponse<IEnumerable<CertificateDto>>> GetOEPCertificatesAsync(Guid oepId);
        Task<ApiResponse<OEPDto>> GetOEPByIdAsync(Guid oepId);
        Task<ApiResponse<IEnumerable<MonthlyReportDto>>> GetMonthlyReportsAsync(Guid oepId, int year);
    }
}