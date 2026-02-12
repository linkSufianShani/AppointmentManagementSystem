// AppointmentManagementSystem.Core/Entities/TrainingProgress.cs
using System;

namespace AppointmentManagementSystem.Core.Entities
{
    public class TrainingProgress
    {
        public Guid Id { get; set; }
        public Guid AppointmentId { get; set; }
        public Guid ModuleId { get; set; }
        public Guid UserId { get; set; }
        public decimal ProgressPercentage { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? LastAccessed { get; set; }

        // Navigation properties
        public virtual Appointment Appointment { get; set; }
        public virtual TrainingModule Module { get; set; }
        public virtual User User { get; set; }
    }
}