// AppointmentManagementSystem.Core/DTOs/CenterDTOs.cs
namespace AppointmentManagementSystem.Core.DTOs
{
    public class TrainingCenterDto
    {
        public Guid Id { get; set; }
        public string CenterCode { get; set; }
        public string CenterName { get; set; }
        public string City { get; set; }
        public string Address { get; set; }
        public int Capacity { get; set; }
        public string ContactPerson { get; set; }
        public string ContactPhone { get; set; }
        public string Email { get; set; }
        public bool IsApproved { get; set; }
        public int DailyQuota { get; set; }
        public int CurrentAllocation { get; set; }
        public int AvailableSlots { get; set; }
        public object CreatedAt { get; set; }
        public object ApprovedDate { get; set; }
    }

    public class CenterAllocationRequest
    {
        public Guid CenterId { get; set; }
        public string City { get; set; }
        public int DailyQuota { get; set; }
        public int RetakePercentage { get; set; }
    }

    public class CenterPerformanceDto
    {
        public string CenterName { get; set; }
        public string City { get; set; }
        public int TotalCandidates { get; set; }
        public int SuccessfulCandidates { get; set; }
        public int FailedCandidates { get; set; }
        public int NoShowCount { get; set; }
        public decimal AverageScore { get; set; }
        public decimal SuccessRate { get; set; }
    }
}