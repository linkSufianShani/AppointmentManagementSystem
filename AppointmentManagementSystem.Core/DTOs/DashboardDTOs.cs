// AppointmentManagementSystem.Core/DTOs/DashboardDTOs.cs
using AppointmentManagementSystem.Core.Entities;
using AppointmentManagementSystem.Core.Interfaces;
using System.Collections.Generic;

namespace AppointmentManagementSystem.Core.DTOs
{
    public class MinistryDashboardDto
    {
        public int TotalCenters { get; set; }
        public int TotalCandidates { get; set; }
        public int CertifiedCandidates { get; set; }
        public int CenterGrowth { get; set; }
        public decimal CertificationRate { get; set; }
        public List<CityWiseDataDto> CityWiseData { get; set; }
        public List<CenterPerformanceDto> TopPerformers { get; set; }
        public List<CenterPerformanceDto> LowPerformers { get; set; }
    }

    public class CityWiseDataDto
    {
        public string City { get; set; }
        public int TotalCenters { get; set; }
        public int TotalCandidates { get; set; }
        public int CertifiedCandidates { get; set; }
        public decimal AverageScore { get; set; }
    }

    public class SuperAdminDashboardDto
    {
        public int TotalUsers { get; set; }
        public int ActiveAppointments { get; set; }
        public int PendingPayments { get; set; }
        public int TodayAppointments { get; set; }
        public int GhostCandidates { get; set; }
        public int TotalCenters { get; set; }
        public int TotalAppointments { get; set; }
        public int PendingApprovalCenters { get; set; }
        public int UserGrowth { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal GhostRevenue { get; set; }
        public PipelineStatusDto PipelineStatus { get; set; }
        public List<PaymentStatusDto> PaymentStatus { get; set; }
    }

    public class PipelineStatusDto
    {
        public int Applied { get; set; }
        public int InTraining { get; set; }
        public int Allocated { get; set; }
        public int Completed { get; set; }
        public int Certified { get; set; }
    }

    public class CenterDashboardDto
    {
        public Guid CenterId { get; set; }
        public string CenterName { get; set; }
        public string CenterCode { get; set; }
        public int TodayAppointments { get; set; }
        public int CompletedToday { get; set; }
        public int PendingToday { get; set; }
        public int MonthlyCandidates { get; set; }
        public int MonthlyCompleted { get; set; }
        public int AvailableSlots { get; set; }
        public int UsedCapacity { get; set; }
        public int TotalCapacity { get; set; }
        public int MissedToday { get; set; }
        public string City { get; set; }
        public DateTime TodayDate { get; set; }
        public decimal MonthlySuccessRate { get; set; }
        public List<DailyAppointmentDto> DailyAppointments { get; set; }
    }

    public class DailyAppointmentDto
    {
        public Guid AppointmentId { get; set; }
        public string TimeSlot { get; set; }
        public string CandidateName { get; set; }
        public string CNIC { get; set; }
        public string AppointmentNumber { get; set; }
        public string PaymentStatus { get; set; }
        public string Status { get; set; }
        public bool BiometricDone { get; set; }
        public bool CertificateIssued { get; set; }
        public bool IsRetake { get; set; }
        public bool TrainingCompleted { get; set; }
    }
}