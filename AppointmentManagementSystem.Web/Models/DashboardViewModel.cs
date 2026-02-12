namespace AppointmentManagementSystem.Web.Models
{
    //public class DashboardViewModel
    //{
    //    public string UserName { get; set; }
    //    public string UserRole { get; set; }
    //    public string UserId { get; set; }
    //    public List<DashboardStat> DashboardStats { get; set; } = new();
    //    public List<RecentActivity> RecentActivities { get; set; } = new();
    //    public List<ChartData> AppointmentStatistics { get; set; } = new();
    //    public List<CenterPerformance> CenterPerformances { get; set; } = new();
    //    public List<CandidateStatus> CandidateStatuses { get; set; } = new();
    //    public SystemHealth SystemHealth { get; set; } = new();
    //    public List<Notification> Notifications { get; set; } = new();
    //    public int PendingApprovals { get; set; }
    //    public int NewNotifications { get; set; }
    //}

    public class DashboardStat
    {
        public string Title { get; set; }
        public string Value { get; set; }
        public string Icon { get; set; }
        public string Color { get; set; }
        public string Trend { get; set; }
        public double TrendPercentage { get; set; }
    }

    public class ChartData
    {
        public string Period { get; set; }
        public int Appointments { get; set; }
        public int Completed { get; set; }
        public int Cancelled { get; set; }
    }

    public class CenterPerformance
    {
        public int CenterId { get; set; }
        public string CenterName { get; set; }
        public string City { get; set; }
        public int TotalCandidates { get; set; }
        public int Certified { get; set; }
        public int Failed { get; set; }
        public double CertificationRate { get; set; }
        public double AttendanceRate { get; set; }
    }

    public class CandidateStatus
    {
        public string Status { get; set; }
        public int Count { get; set; }
        public string Color { get; set; }
    }

    public class SystemHealth
    {
        public double ServerUptime { get; set; } = 99.9;
        public double DatabasePerformance { get; set; } = 98;
        public double ApiResponseTime { get; set; } = 245;
        public int ActiveSessions { get; set; } = 1284;
        public double ErrorRate { get; set; } = 0.02;
        public double LoadTime { get; set; } = 1.2;
    }

    public class Notification
    {
        public int Id { get; set; }
        public string Message { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
        public string Type { get; set; }
    }
}
