// AppointmentManagementSystem.Core/Entities/OEP.cs
using System;
using System.Collections.Generic;

namespace AppointmentManagementSystem.Core.Entities
{
    public class OEP
    {
        public Guid Id { get; set; }
        public string LicenseNumber { get; set; }
        public string OrganizationName { get; set; }
        public string ContactPerson { get; set; }
        public string ContactPhone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public bool IsActive { get; set; }
        public bool IsGovernmentLicensed { get; set; }
        public DateTime CreatedAt { get; set; }
        public Guid UserId { get; set; }

        // Navigation properties
        public virtual User User { get; set; }
        public virtual ICollection<Appointment> Appointments { get; set; }
    }
}