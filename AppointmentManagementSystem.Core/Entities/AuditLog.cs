// AppointmentManagementSystem.Core/Entities/AuditLog.cs
using System;

namespace AppointmentManagementSystem.Core.Entities
{
    public class AuditLog
    {
        public Guid Id { get; set; }
        public Guid? UserId { get; set; }
        public string Action { get; set; }
        public string EntityType { get; set; }
        public Guid? EntityId { get; set; }
        public string OldValues { get; set; }
        public string NewValues { get; set; }
        public string IPAddress { get; set; }
        public string UserAgent { get; set; }
        public DateTime Timestamp { get; set; }

        // Navigation properties
        public virtual User User { get; set; }
    }
}