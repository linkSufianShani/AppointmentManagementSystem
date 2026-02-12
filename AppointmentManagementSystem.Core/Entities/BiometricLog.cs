// AppointmentManagementSystem.Core/Entities/BiometricLog.cs
using System;

namespace AppointmentManagementSystem.Core.Entities
{
    public class BiometricLog
    {
        public Guid Id { get; set; }
        public Guid AppointmentId { get; set; }
        public Guid UserId { get; set; }
        public string BiometricType { get; set; }
        public DateTime BiometricTime { get; set; }
        public string Location { get; set; }
        public string DeviceId { get; set; }
        public bool IsVerified { get; set; }
        public string NADRAResponse { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation properties
        public virtual Appointment Appointment { get; set; }
        public virtual User User { get; set; }
    }
}