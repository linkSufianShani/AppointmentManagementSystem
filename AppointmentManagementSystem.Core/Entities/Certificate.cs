// AppointmentManagementSystem.Core/Entities/Certificate.cs
using System;

namespace AppointmentManagementSystem.Core.Entities
{
    public class Certificate
    {
        public Guid Id { get; set; }
        public string CertificateNumber { get; set; }
        public Guid AppointmentId { get; set; }
        public Guid UserId { get; set; }
        public Guid TrainingCenterId { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string QRCodeUrl { get; set; }
        public string CertificateUrl { get; set; }
        public int StatusId { get; set; }
        public Guid? VerifiedBy { get; set; }
        public DateTime? VerifiedAt { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation properties
        public virtual Appointment Appointment { get; set; }
        public virtual User User { get; set; }
        public virtual TrainingCenter TrainingCenter { get; set; }
        public virtual User Verifier { get; set; }
    }
}