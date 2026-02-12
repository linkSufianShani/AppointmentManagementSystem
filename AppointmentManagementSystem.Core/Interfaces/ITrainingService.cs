// AppointmentManagementSystem.Core/Interfaces/ITrainingService.cs
using AppointmentManagementSystem.Core.DTOs;
using AppointmentManagementSystem.Core.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface ITrainingService
    {
        Task<ApiResponse<TrainingModuleDto>> CreateModuleAsync(TrainingModuleDto request, Guid adminId);
        Task<ApiResponse<TrainingModuleDto>> UpdateModuleAsync(Guid moduleId, TrainingModuleDto request);
        Task<ApiResponse<IEnumerable<TrainingModuleDto>>> GetAllModulesAsync();
        Task<ApiResponse<IEnumerable<TrainingModuleDto>>> GetModulesByAppointmentAsync(Guid appointmentId);
        Task<ApiResponse<bool>> UpdateTrainingProgressAsync(TrainingProgressRequest request);
        Task<ApiResponse<AssessmentResultDto>> SubmitAssessmentAsync(AssessmentRequest request);
        Task<ApiResponse<bool>> MarkTrainingCompleteAsync(Guid appointmentId);
        Task<ApiResponse<decimal>> GetTrainingProgressAsync(Guid appointmentId);
        Task<ApiResponse<bool>> CheckTrainingCompletionAsync(Guid appointmentId);
        Task<ApiResponse<IEnumerable<TrainingProgress>>> GetUserTrainingProgressAsync(Guid userId);
    }
}