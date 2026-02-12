// AppointmentManagementSystem.Core/Entities/AppointmentSlot.cs
using System;

namespace AppointmentManagementSystem.Core.Entities
{
    public class AppointmentSlot
    {
        public Guid Id { get; set; }
        public Guid TrainingCenterId { get; set; }
        public DateTime SlotDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int MaxCapacity { get; set; }
        public int BookedCount { get; set; }
        public bool IsActive { get; set; }
        public bool IsHoliday { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation properties
        public virtual TrainingCenter TrainingCenter { get; set; }
        public virtual ICollection<Appointment> Appointments { get; set; }
    }
}