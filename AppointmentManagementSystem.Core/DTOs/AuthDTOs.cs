// AppointmentManagementSystem.Core/DTOs/AuthDTOs.cs
using System.ComponentModel.DataAnnotations;

namespace AppointmentManagementSystem.Core.DTOs
{
    public class RegisterRequest
    {
        [Required]
        [StringLength(15)]
        public string CNIC { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; }

        [Required]
        [Phone]
        public string PhoneNumber { get; set; }

        [EmailAddress]
        public string Email { get; set; }

        [Required]
        public int RoleId { get; set; }
    }

    public class LoginRequest
    {
        [Required]
        public string PhoneNumber { get; set; }

        [Required]
        public string OTP { get; set; }
    }

    public class SendOTPRequest
    {
        [Required]
        public string PhoneNumber { get; set; }
    }

    public class AuthResponse
    {
        public string Token { get; set; }
        public DateTime Expiration { get; set; }
        public UserDto User { get; set; }
    }

    public class UserDto
    {
        public Guid Id { get; set; }
        public string CNIC { get; set; }
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
    }
    public class LoginWithOTPRequest
    {
        [Required(ErrorMessage = "Phone number is required")]
        [RegularExpression(@"^\+?[1-9]\d{1,14}$", ErrorMessage = "Invalid phone number format")]
        public string PhoneNumber { get; set; }

        [Required(ErrorMessage = "OTP is required")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP must be 6 digits")]
        public string OTP { get; set; }
    }
}