// AppointmentManagementSystem.Core/DTOs/OEPDTOs.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AppointmentManagementSystem.Core.DTOs
{
    public class OEPDto
    {
        public Guid Id { get; set; }
        public string LicenseNumber { get; set; }
        public string OrganizationName { get; set; }
        public string ContactPerson { get; set; }
        public string ContactPhone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public int TotalCandidates { get; set; }
        public int CompletedCandidates { get; set; }
        public int CertifiedCandidates { get; set; }
    }

    public class BulkUploadRequest
    {
        [Required]
        public List<CandidateUploadDto> Candidates { get; set; }

        [Required]
        public Guid OEPId { get; set; }
    }

    public class CandidateUploadDto
    {
        [Required]
        public string CNIC { get; set; }

        [Required]
        public string FullName { get; set; }

        [Required]
        [Phone]
        public string PhoneNumber { get; set; }

        public string Email { get; set; }

        public string City { get; set; }

        public bool IsRetake { get; set; }
    }

    public class OEPDashboardDto
    {
        public Guid OEPId { get; set; }
        public string OrganizationName { get; set; }
        public string Email { get; set; }
        public string ContactPhone { get; set; }
        public string ContactPerson { get; set; }
        public string LicenseNumber { get; set; }
        public int TotalCandidates { get; set; }
        public decimal SuccessRate { get; set; }
        public int PendingCandidates { get; set; }
        public int CompletedCandidates { get; set; }
        public int CertifiedCandidates { get; set; }
        public int CertificationRate { get; set; }
        public int FailedCandidates { get; set; }
        public List<MonthlyReportDto> MonthlyReports { get; set; }
    }

    public class MonthlyReportDto
    {
        public string Month { get; set; }
        public int Year { get; set; }
        public int Failed { get; set; }
        public int TotalBookings { get; set; }
        public int Completed { get; set; }
        public int Certified { get; set; }
    }
}