// AppointmentManagementSystem.Core/Entities/Assessment.cs
using System;

namespace AppointmentManagementSystem.Core.Entities
{
    public class Assessment
    {
        public Guid Id { get; set; }
        public Guid AppointmentId { get; set; }
        public Guid UserId { get; set; }
        public int? TotalQuestions { get; set; }
        public int? CorrectAnswers { get; set; }
        public decimal? Score { get; set; }
        public bool? Passed { get; set; }
        public DateTime AssessmentDate { get; set; }
        public int? TimeTakenMinutes { get; set; }
        public bool IsRetakeAllowed { get; set; }
        public int MaxRetakes { get; set; }
        public int CurrentRetake { get; set; }

        // Navigation properties
        public virtual Appointment Appointment { get; set; }
        public virtual User User { get; set; }
    }
}