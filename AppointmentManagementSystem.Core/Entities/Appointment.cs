// AppointmentManagementSystem.Core/Entities/Appointment.cs
using System;
using System.Collections.Generic;

namespace AppointmentManagementSystem.Core.Entities
{
    public class Appointment
    {
        public Guid Id { get; set; }
        public string AppointmentNumber { get; set; }
        public Guid UserId { get; set; }
        public Guid TrainingCenterId { get; set; }
        public Guid SlotId { get; set; }
        public DateTime AppointmentDate { get; set; }
        public TimeSpan AppointmentTime { get; set; }
        public int StatusId { get; set; }
        public int PaymentStatusId { get; set; }
        public decimal? Amount { get; set; }
        public string TransactionId { get; set; }
        public string PaymentMethod { get; set; }
        public DateTime? PaymentDate { get; set; }
        public Guid? OEPId { get; set; }
        public bool IsRetake { get; set; }
        public int Priority { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? HoldExpiry { get; set; }
        public DateTime? CancelledAt { get; set; }
        public Guid? CancelledBy { get; set; }

        // Navigation properties
        public virtual User User { get; set; }
        public virtual TrainingCenter TrainingCenter { get; set; }
        public virtual AppointmentSlot Slot { get; set; }
        public virtual OEP OEP { get; set; }
        public virtual User Canceller { get; set; }
        public virtual ICollection<BiometricLog> BiometricLogs { get; set; }
        public virtual ICollection<TrainingProgress> TrainingProgresses { get; set; }
        public virtual ICollection<Assessment> Assessments { get; set; }
        public virtual ICollection<Certificate> Certificates { get; set; }
    }
}