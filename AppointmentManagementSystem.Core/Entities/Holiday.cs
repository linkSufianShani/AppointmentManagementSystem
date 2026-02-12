// AppointmentManagementSystem.Core/Entities/Holiday.cs
using System;

namespace AppointmentManagementSystem.Core.Entities
{
    public class Holiday
    {
        public Guid Id { get; set; }
        public DateTime HolidayDate { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string HolidayType { get; set; }
        public bool IsRecurring { get; set; }
        public Guid? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation properties
        public virtual User Creator { get; set; }
    }
}