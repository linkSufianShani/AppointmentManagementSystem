// AppointmentManagementSystem.Core/Entities/User.cs
using System;
using System.Collections.Generic;
using System.Reflection.Metadata;

namespace AppointmentManagementSystem.Core.Entities
{
    public class User
    {
        public Guid Id { get; set; }
        public string CNIC { get; set; }
        public string FullName { get; set; }
        public string? Email { get; set; }
        public string PhoneNumber { get; set; }
        public string? PasswordHash { get; set; }
        public int RoleId { get; set; }
        public bool IsActive { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
        public string? OTP { get; set; }
        public DateTime? OTPExpiry { get; set; }

        // Navigation properties
        public virtual ICollection<Appointment> Appointments { get; set; }

        // Appointments cancelled by this user
        public virtual ICollection<Appointment> CancelledAppointments { get; set; }

        // Documents owned by this user
        public virtual ICollection<Document> Documents { get; set; }

        // Documents verified by this user
        public virtual ICollection<Document> VerifiedDocuments { get; set; }

        // Passport history for this user
        public virtual ICollection<PassportHistory> PassportHistories { get; set; }

        // Audit logs for actions performed by this user
        public virtual ICollection<AuditLog> AuditLogs { get; set; }

        // Certificates owned by this user
        public virtual ICollection<Certificate> Certificates { get; set; }

        // Certificates verified by this user
        public virtual ICollection<Certificate> VerifiedCertificates { get; set; }
    }
}