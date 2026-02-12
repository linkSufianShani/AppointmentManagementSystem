// AppointmentManagementSystem.Core/DTOs/CertificateDTOs.cs
using System;
using System.ComponentModel.DataAnnotations;

namespace AppointmentManagementSystem.Core.DTOs
{
    public class CertificateDto
    {
        public Guid Id { get; set; }
        public string CertificateNumber { get; set; }
        public string UserName { get; set; }
        public string UserCNIC { get; set; }
        public string TrainingCenterName { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string QRCodeUrl { get; set; }
        public string CertificateUrl { get; set; }
        public string Status { get; set; }
        public bool IsVerified { get; set; }
        public DateTime? VerifiedAt { get; set; }
    }

    public class VerifyCertificateRequest
    {
        [Required]
        public string CertificateNumber { get; set; }

        [Required]
        public string CNIC { get; set; }
    }

    public class VerifyCertificateResponse
    {
        public bool IsValid { get; set; }
        public CertificateDto Certificate { get; set; }
        public string Message { get; set; }
        public object AdditionalData { get; set; } // Add this property
    }

    public class GenerateCertificateRequest
    {
        [Required]
        public Guid AppointmentId { get; set; }

        [Required]
        public Guid UserId { get; set; }

        [Required]
        public Guid TrainingCenterId { get; set; }

        public DateTime? ExpiryDate { get; set; }
    }
}