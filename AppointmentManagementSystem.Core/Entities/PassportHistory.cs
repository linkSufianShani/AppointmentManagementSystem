// AppointmentManagementSystem.Core/Entities/PassportHistory.cs
using System;

namespace AppointmentManagementSystem.Core.Entities
{
    public class PassportHistory
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string PassportNumber { get; set; }
        public string Country { get; set; }
        public DateTime? IssueDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public Guid? CreatedBy { get; set; }
        public int SequenceNumber { get; set; }

        // Navigation properties
        public virtual User User { get; set; }
        public virtual User Creator { get; set; }
    }
}