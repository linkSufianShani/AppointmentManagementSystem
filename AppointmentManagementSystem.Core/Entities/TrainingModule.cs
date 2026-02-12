// AppointmentManagementSystem.Core/Entities/TrainingModule.cs
using System;

namespace AppointmentManagementSystem.Core.Entities
{
    public class TrainingModule
    {
        public Guid Id { get; set; }
        public string ModuleCode { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public int DurationMinutes { get; set; }
        public bool IsMandatory { get; set; }
        public bool IsActive { get; set; }
        public string ContentType { get; set; }
        public string ContentUrl { get; set; }
        public Guid? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public virtual User Creator { get; set; }
        public virtual ICollection<TrainingProgress> TrainingProgresses { get; set; }
    }
}