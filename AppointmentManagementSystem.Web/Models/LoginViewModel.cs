using AppointmentManagementSystem.Core.DTOs;
using System.ComponentModel.DataAnnotations;

namespace AppointmentManagementSystem.Web.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Phone number is required")]
        [Phone(ErrorMessage = "Invalid phone number format")]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }

        [Display(Name = "OTP")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP must be 6 digits")]
        public string OTP { get; set; }

        public bool ShowOTP { get; set; }
        public bool IsLoading { get; set; }
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "CNIC is required")]
        [RegularExpression(@"^\d{5}-\d{7}-\d{1}$", ErrorMessage = "CNIC format: 12345-1234567-1")]
        public string CNIC { get; set; }

        [Required(ErrorMessage = "Full name is required")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Phone number is required")]
        [Phone(ErrorMessage = "Invalid phone number format")]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }

        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; }

        [Required(ErrorMessage = "User type is required")]
        [Display(Name = "User Type")]
        public int RoleId { get; set; }
    }

    public class DashboardViewModel
    {
        public string UserRole { get; set; }
        public string UserName { get; set; }
        public string UserEmail { get; set; }
        public Guid UserId { get; set; }
        public List<AppointmentDto> Appointments { get; set; } = new();
        public List<DashboardStat> DashboardStats { get; set; } = new();
        public List<RecentActivity> RecentActivities { get; set; } = new();
        public List<string> AvailableCities { get; set; } = new();
        public MinistryDashboardDto MinistryData { get; set; }
        public SuperAdminDashboardDto SuperAdminData { get; set; }
        public CenterDashboardDto CenterData { get; set; }
        public OEPDashboardDto OEPData { get; set; }
        public List<CandidateUploadDto> OEPCandidates { get; set; }
    }

    public class AppointmentViewModel
    {
        public List<AppointmentDto> Appointments { get; set; } = new();
        public List<string> AvailableCities { get; set; } = new();
    }

    public class BookAppointmentViewModel
    {
        [Required(ErrorMessage = "CNIC is required")]
        public string CNIC { get; set; }

        [Required(ErrorMessage = "Preferred date is required")]
        [DataType(DataType.Date)]
        [Display(Name = "Preferred Date")]
        public DateTime PreferredDate { get; set; }

        [Required(ErrorMessage = "City is required")]
        public string City { get; set; }

        [Display(Name = "Is Retake")]
        public bool IsRetake { get; set; }
    }

    public class PaymentViewModel
    {
        [Required]
        public Guid AppointmentId { get; set; }

        [Required]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; }

        [Required]
        [Display(Name = "Transaction ID")]
        public string TransactionId { get; set; }

        [Required]
        [Range(1, 100000, ErrorMessage = "Amount must be greater than 0")]
        public decimal Amount { get; set; }
    }

    //public class StatCard
    //{
    //    public string Title { get; set; }
    //    public string Value { get; set; }
    //    public string Icon { get; set; }
    //    public string Color { get; set; }
    //    public decimal PercentageChange { get; set; }
    //    public string Trend { get; set; }
    //}

    public class RecentActivity
    {
        public DateTime Date { get; set; }
        public string Title { get; set; }
        public string Status { get; set; }
        public string Details { get; set; }
        public string UserName { get; set; }
        public string EntityType { get; set; }
        public Guid? EntityId { get; set; }
    }
    public class ApiSettings
    {
        public string BaseUrl { get; set; } = "https://localhost:5001";
        public int TimeoutSeconds { get; set; } = 30;
        public string ApiKey { get; set; }
    }
    public class ActivityDto
    {
        public Guid Id { get; set; }
        public string AppointmentNumber { get; set; }
        public string TrainingCenterName { get; set; }
        public string TrainingCenterCity { get; set; }
        public DateTime AppointmentDate { get; set; }
        public TimeSpan AppointmentTime { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
