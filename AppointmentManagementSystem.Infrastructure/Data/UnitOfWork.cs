// AppointmentManagementSystem.Infrastructure/Data/UnitOfWork.cs
using AppointmentManagementSystem.Core.Interfaces;
using AppointmentManagementSystem.Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Infrastructure.Data
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;

        // Remove the Infrastructure namespace from interfaces
        private IUserRepository _users;
        private IAppointmentRepository _appointments;
        private ITrainingCenterRepository _trainingCenters;
        private IAppointmentSlotRepository _appointmentSlots;
        private IDocumentRepository _documents;
        private IOEPRepository _oeps;
        private ITrainingModuleRepository _trainingModules;
        private ITrainingProgressRepository _trainingProgress;
        private IBiometricLogRepository _biometricLogs;
        private ICertificateRepository _certificates;
        private IAssessmentRepository _assessments;
        private IAuditLogRepository _auditLogs;
        private IHolidayRepository _holidays;
        private ISystemConfigurationRepository _systemConfigurations;
        private IPassportHistoryRepository _passportHistories;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }

        // Use Core.Interfaces only
        public IUserRepository Users => _users ??= new UserRepository(_context);
        public IAppointmentRepository Appointments => _appointments ??= new AppointmentRepository(_context);
        public ITrainingCenterRepository TrainingCenters => _trainingCenters ??= new TrainingCenterRepository(_context);
        public IAppointmentSlotRepository AppointmentSlots => _appointmentSlots ??= new AppointmentSlotRepository(_context);
        public IDocumentRepository Documents => _documents ??= new DocumentRepository(_context);
        public IOEPRepository OEPs => _oeps ??= new OEPRepository(_context);
        public ITrainingModuleRepository TrainingModules => _trainingModules ??= new TrainingModuleRepository(_context);
        public ITrainingProgressRepository TrainingProgress => _trainingProgress ??= new TrainingProgressRepository(_context);
        public IBiometricLogRepository BiometricLogs => _biometricLogs ??= new BiometricLogRepository(_context);
        public ICertificateRepository Certificates => _certificates ??= new CertificateRepository(_context);
        public IAssessmentRepository Assessments => _assessments ??= new AssessmentRepository(_context);
        public IAuditLogRepository AuditLogs => _auditLogs ??= new AuditLogRepository(_context);
        public IHolidayRepository Holidays => _holidays ??= new HolidayRepository(_context);
        public ISystemConfigurationRepository SystemConfigurations => _systemConfigurations ??= new SystemConfigurationRepository(_context);
        public IPassportHistoryRepository PassportHistories => _passportHistories ??= new PassportHistoryRepository(_context);

        public async Task<int> CompleteAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}