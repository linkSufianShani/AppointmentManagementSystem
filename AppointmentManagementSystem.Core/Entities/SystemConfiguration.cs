// AppointmentManagementSystem.Core/Entities/SystemConfiguration.cs
using System;

namespace AppointmentManagementSystem.Core.Entities
{
    public class SystemConfiguration
    {
        public Guid Id { get; set; }
        public string ConfigKey { get; set; }
        public string ConfigValue { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}