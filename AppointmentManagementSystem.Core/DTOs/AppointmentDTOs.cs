// AppointmentManagementSystem.Core/DTOs/AppointmentDTOs.cs
using System;
using System.ComponentModel.DataAnnotations;

namespace AppointmentManagementSystem.Core.DTOs
{
    public class CreateAppointmentRequest
    {
        [Required]
        public string CNIC { get; set; }

        [Required]
        public DateTime PreferredDate { get; set; }

        public string City { get; set; }

        public Guid? OEPId { get; set; }

        public bool IsRetake { get; set; }
    }

    public class AppointmentDto
    {
        public Guid Id { get; set; }
        public string AppointmentNumber { get; set; }
        public string UserName { get; set; }
        public string UserCNIC { get; set; }
        public string TrainingCenterName { get; set; }
        public string TrainingCenterCity { get; set; }
        public DateTime AppointmentDate { get; set; }
        public TimeSpan AppointmentTime { get; set; }
        public string Status { get; set; }
        public string UserEmail { get; set; }
        public string TrainingCenterAddress { get; set; }
        public string PaymentStatus { get; set; }
        public string TransactionId { get; set; }
        public string PaymentMethod { get; set; }
        public string UserPhone { get; set; }
        public string CertificateUrl { get; set; }
        public decimal? Amount { get; set; }
        public bool IsRetake { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime PaymentDate { get; set; }
        public DateTime? HoldExpiry { get; set; }
        public bool HasCertificate { get; set; }
        public Guid UserId { get; set; }
        public Guid TrainingCenterId { get; set; }
    }

    public class SlotAvailabilityRequest
    {
        [Required]
        public string City { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }
    }

    public class AvailableSlotDto
    {
        public DateTime SlotDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int AvailableSlots { get; set; }
        public bool IsFullyBooked { get; set; }
    }

    public class PaymentRequest
    {
        [Required]
        public Guid AppointmentId { get; set; }

        [Required]
        public string PaymentMethod { get; set; }

        [Required]
        public string TransactionId { get; set; }
        public string AppointmentNumber { get; set; }

        public decimal Amount { get; set; }
        public string CNIC { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
    }
    public class RescheduleAppointmentRequest
    {
        [Required]
        public Guid AppointmentId { get; set; }

        [Required]
        public DateTime NewDate { get; set; }

        [Required]
        public TimeSpan NewTime { get; set; }

        public string Reason { get; set; }
    }
}