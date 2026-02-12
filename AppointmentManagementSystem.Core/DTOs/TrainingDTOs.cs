// AppointmentManagementSystem.Core/DTOs/TrainingDTOs.cs
using System;

namespace AppointmentManagementSystem.Core.DTOs
{
    public class TrainingModuleDto
    {
        public Guid Id { get; set; }
        public string ModuleCode { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public int DurationMinutes { get; set; }
        public bool IsMandatory { get; set; }
        public string ContentType { get; set; }
        public string ContentUrl { get; set; }
        public decimal ProgressPercentage { get; set; }
        public bool IsCompleted { get; set; }
        public string ThumbnailUrl { get; set; }
        public bool IsLocked { get; set; }
    }

    public class TrainingProgressRequest
    {
        public Guid AppointmentId { get; set; }
        public Guid ModuleId { get; set; }
        public decimal ProgressPercentage { get; set; }
        public bool MarkAsCompleted { get; set; }
    }

    public class AssessmentRequest
    {
        public Guid AppointmentId { get; set; }
        public List<QuestionAnswer> Answers { get; set; }
        public int TimeTakenMinutes { get; set; }
    }

    public class QuestionAnswer
    {
        public Guid QuestionId { get; set; }
        public string SelectedOption { get; set; }
    }

    public class AssessmentResultDto
    {
        public Guid AssessmentId { get; set; }
        public int TotalQuestions { get; set; }
        public int CorrectAnswers { get; set; }
        public decimal Score { get; set; }
        public bool Passed { get; set; }
        public bool CanRetake { get; set; }
        public int RetakesLeft { get; set; }
    }
}