// AppointmentManagementSystem.Core/Interfaces/IUnitOfWork.cs
using System;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IUserRepository Users { get; }
        IAppointmentRepository Appointments { get; }
        ITrainingCenterRepository TrainingCenters { get; }
        IAppointmentSlotRepository AppointmentSlots { get; }
        IDocumentRepository Documents { get; }
        IOEPRepository OEPs { get; }
        ITrainingModuleRepository TrainingModules { get; }
        ITrainingProgressRepository TrainingProgress { get; }
        IBiometricLogRepository BiometricLogs { get; }
        ICertificateRepository Certificates { get; }
        IAssessmentRepository Assessments { get; }
        IAuditLogRepository AuditLogs { get; }
        IHolidayRepository Holidays { get; }
        ISystemConfigurationRepository SystemConfigurations { get; }
        IPassportHistoryRepository PassportHistories { get; }

        Task<int> CompleteAsync();
    }
}