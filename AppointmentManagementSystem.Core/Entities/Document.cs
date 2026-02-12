// AppointmentManagementSystem.Core/Entities/Document.cs
using System;

namespace AppointmentManagementSystem.Core.Entities
{
    public class Document
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string DocumentType { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public long? FileSize { get; set; }
        public string MimeType { get; set; }
        public bool IsVerified { get; set; }
        public Guid? VerifiedBy { get; set; }
        public DateTime? VerifiedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }

        // Navigation properties
        public virtual User User { get; set; }
        public virtual User Verifier { get; set; }
    }
}