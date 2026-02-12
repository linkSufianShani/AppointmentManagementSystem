// AppointmentManagementSystem.Core/Entities/TrainingCenter.cs
using System;
using System.Collections.Generic;

namespace AppointmentManagementSystem.Core.Entities
{
    public class TrainingCenter
    {
        public Guid Id { get; set; }
        public string CenterCode { get; set; }
        public string CenterName { get; set; }
        public string City { get; set; }
        public string Address { get; set; }
        public int Capacity { get; set; }
        public string ContactPerson { get; set; }
        public string ContactPhone { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; }
        public bool IsApproved { get; set; }
        public Guid? ApprovedBy { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public int DailyQuota { get; set; }
        public int CurrentAllocation { get; set; }

        // Navigation properties
        public virtual User Approver { get; set; }
        public virtual ICollection<Appointment> Appointments { get; set; }
        public virtual ICollection<AppointmentSlot> AppointmentSlots { get; set; }
        public virtual ICollection<Certificate> Certificates { get; set; }
    }
}