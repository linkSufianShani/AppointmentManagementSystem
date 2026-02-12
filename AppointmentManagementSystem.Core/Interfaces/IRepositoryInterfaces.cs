// AppointmentManagementSystem.Core/Interfaces/IRepositoryInterfaces.cs
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace AppointmentManagementSystem.Core.Interfaces
{

    // Specific Repository Interfaces
    public interface IUserRepository : IRepository<Core.Entities.User>
    {
        Task<Core.Entities.User> GetByCNICAsync(string cnic);
        Task<Core.Entities.User> GetByPhoneNumberAsync(string phoneNumber);
        Task<IEnumerable<Core.Entities.User>> GetUsersByRoleAsync(int roleId);
        Task<bool> CNICExistsAsync(string cnic);
        Task<bool> PhoneNumberExistsAsync(string phoneNumber);
        Task UpdateLastLoginAsync(Guid userId);
        Task UpdateOTPAsync(Guid userId, string otp, DateTime expiry);
    }

    public interface IAppointmentRepository : IRepository<Core.Entities.Appointment>
    {
        Task<Core.Entities.Appointment> GetByAppointmentNumberAsync(string appointmentNumber);
        Task<IEnumerable<Core.Entities.Appointment>> GetUserAppointmentsAsync(Guid userId);
        Task<IEnumerable<Core.Entities.Appointment>> GetCenterAppointmentsAsync(Guid centerId, DateTime date);
        Task<IEnumerable<Core.Entities.Appointment>> GetAppointmentsByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<IEnumerable<Core.Entities.Appointment>> GetExpiredPendingAppointmentsAsync();
        Task<Core.Entities.Appointment> GetActiveAppointmentByUserIdAsync(Guid userId);
        Task<bool> HasActiveAppointmentAsync(Guid userId);
        Task<IEnumerable<Core.Entities.Appointment>> GetAppointmentsByStatusAsync(int statusId);
        Task<IEnumerable<Core.Entities.Appointment>> GetTodayAppointmentsByCenterAsync(Guid centerId);
    }

    public interface ITrainingCenterRepository : IRepository<Core.Entities.TrainingCenter>
    {
        Task<Core.Entities.TrainingCenter> GetByCenterCodeAsync(string centerCode);
        Task<IEnumerable<Core.Entities.TrainingCenter>> GetCentersByCityAsync(string city);
        Task<IEnumerable<Core.Entities.TrainingCenter>> GetApprovedCentersAsync();
        Task<IEnumerable<Core.Entities.TrainingCenter>> GetPendingApprovalCentersAsync();
        Task<bool> IncrementAllocationAsync(Guid centerId);
        Task<bool> DecrementAllocationAsync(Guid centerId);
        Task<IEnumerable<string>> GetAvailableCitiesAsync();
        Task<IEnumerable<Core.Entities.TrainingCenter>> SearchCentersAsync(string searchTerm);
    }

    public interface IAppointmentSlotRepository : IRepository<Core.Entities.AppointmentSlot>
    {
        Task<IEnumerable<Core.Entities.AppointmentSlot>> GetAvailableSlotsAsync(string city, DateTime date);
        Task<IEnumerable<Core.Entities.AppointmentSlot>> GetSlotsByCenterAndDateAsync(Guid centerId, DateTime date);
        Task<Core.Entities.AppointmentSlot> GetNextAvailableSlotAsync(string city, DateTime fromDate);
        Task<bool> HasAvailableSlotAsync(Guid slotId);
        Task<bool> IncrementBookedCountAsync(Guid slotId);
        Task<bool> DecrementBookedCountAsync(Guid slotId);
        Task<IEnumerable<DateTime>> GetAvailableDatesAsync(string city, DateTime startDate, DateTime endDate);
        Task<IEnumerable<Core.Entities.AppointmentSlot>> GetSlotsWithCapacityAsync(string city, DateTime date, int requiredCapacity);
    }

    public interface IDocumentRepository : IRepository<Core.Entities.Document>
    {
        Task<IEnumerable<Core.Entities.Document>> GetUserDocumentsAsync(Guid userId, string documentType = null);
        Task<IEnumerable<Core.Entities.Document>> GetUnverifiedDocumentsAsync(string documentType = null);
        Task<IEnumerable<Core.Entities.Document>> GetDocumentsByTypeAsync(string documentType);
        Task<Core.Entities.Document> GetCNICDocumentAsync(Guid userId);
        Task<bool> VerifyDocumentAsync(Guid documentId, Guid verifiedBy);
        Task<IEnumerable<Core.Entities.Document>> GetTrainingReportsAsync(Guid centerId, DateTime? date = null);
    }

    public interface IOEPRepository : IRepository<Core.Entities.OEP>
    {
        Task<Core.Entities.OEP> GetByLicenseNumberAsync(string licenseNumber);
        Task<Core.Entities.OEP> GetByUserIdAsync(Guid userId);
        Task<IEnumerable<Core.Entities.OEP>> GetActiveOEPsAsync();
        Task<IEnumerable<Core.Entities.OEP>> GetOEPsWithCandidatesCountAsync();
        Task<bool> IsLicenseNumberUniqueAsync(string licenseNumber);
        Task<int> GetCandidateCountAsync(Guid oepId);
        Task<IEnumerable<Core.Entities.Appointment>> GetOEPAppointmentsAsync(Guid oepId, DateTime? fromDate = null, DateTime? toDate = null);
    }

    public interface ITrainingModuleRepository : IRepository<Core.Entities.TrainingModule>
    {
        Task<Core.Entities.TrainingModule> GetByModuleCodeAsync(string moduleCode);
        Task<IEnumerable<Core.Entities.TrainingModule>> GetActiveModulesAsync();
        Task<IEnumerable<Core.Entities.TrainingModule>> GetMandatoryModulesAsync();
        Task<IEnumerable<Core.Entities.TrainingModule>> GetModulesByTypeAsync(string contentType);
        Task<bool> IsModuleCodeUniqueAsync(string moduleCode);
        Task<IEnumerable<Core.Entities.TrainingModule>> GetModulesWithProgressAsync(Guid appointmentId);
    }

    public interface ITrainingProgressRepository : IRepository<Core.Entities.TrainingProgress>
    {
        Task<Core.Entities.TrainingProgress> GetByAppointmentAndModuleAsync(Guid appointmentId, Guid moduleId);
        Task<IEnumerable<Core.Entities.TrainingProgress>> GetAppointmentProgressAsync(Guid appointmentId);
        Task<IEnumerable<Core.Entities.TrainingProgress>> GetUserProgressAsync(Guid userId);
        Task<decimal> GetOverallProgressAsync(Guid appointmentId);
        Task<bool> IsTrainingCompleteAsync(Guid appointmentId);
        Task<bool> UpdateProgressAsync(Guid appointmentId, Guid moduleId, decimal progressPercentage, bool markAsCompleted = false);
        Task<bool> StartTrainingAsync(Guid appointmentId, Guid moduleId);
    }

    public interface IBiometricLogRepository : IRepository<Core.Entities.BiometricLog>
    {
        Task<IEnumerable<Core.Entities.BiometricLog>> GetAppointmentBiometricsAsync(Guid appointmentId);
        Task<Core.Entities.BiometricLog> GetFirstBiometricAsync(Guid appointmentId);
        Task<Core.Entities.BiometricLog> GetSecondBiometricAsync(Guid appointmentId);
        Task<bool> HasFirstBiometricAsync(Guid appointmentId);
        Task<bool> HasSecondBiometricAsync(Guid appointmentId);
        Task<DateTime?> GetFirstBiometricTimeAsync(Guid appointmentId);
        Task<DateTime?> GetSecondBiometricTimeAsync(Guid appointmentId);
        Task<bool> RecordBiometricAsync(Guid appointmentId, Guid userId, string biometricType, string deviceId, string location);
        Task<TimeSpan?> GetBiometricTimeDifferenceAsync(Guid appointmentId);
    }

    public interface ICertificateRepository : IRepository<Core.Entities.Certificate>
    {
        Task<Core.Entities.Certificate> GetByCertificateNumberAsync(string certificateNumber);
        Task<IEnumerable<Core.Entities.Certificate>> GetUserCertificatesAsync(Guid userId);
        Task<IEnumerable<Core.Entities.Certificate>> GetCenterCertificatesAsync(Guid centerId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<IEnumerable<Core.Entities.Certificate>> GetCertificatesByStatusAsync(int statusId);
        Task<Core.Entities.Certificate> GetCertificateByAppointmentAsync(Guid appointmentId);
        Task<bool> VerifyCertificateAsync(string certificateNumber, Guid verifiedBy);
        Task<IEnumerable<Core.Entities.Certificate>> SearchCertificatesAsync(string searchTerm);
        Task<IEnumerable<Core.Entities.Certificate>> GetExpiringCertificatesAsync(int daysBeforeExpiry);
    }

    public interface IAssessmentRepository : IRepository<Core.Entities.Assessment>
    {
        Task<Core.Entities.Assessment> GetByAppointmentAsync(Guid appointmentId);
        Task<IEnumerable<Core.Entities.Assessment>> GetUserAssessmentsAsync(Guid userId);
        Task<Core.Entities.Assessment> GetLatestAssessmentAsync(Guid appointmentId);
        Task<bool> HasPassedAssessmentAsync(Guid appointmentId);
        Task<int> GetRetakeCountAsync(Guid appointmentId);
        Task<decimal> GetAverageScoreAsync(Guid userId);
        Task<bool> CanRetakeAssessmentAsync(Guid appointmentId);
        Task<IEnumerable<Core.Entities.Assessment>> GetFailedAssessmentsAsync(DateTime? fromDate = null, DateTime? toDate = null);
    }

    public interface IAuditLogRepository : IRepository<Core.Entities.AuditLog>
    {
        Task<IEnumerable<Core.Entities.AuditLog>> GetLogsByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<IEnumerable<Core.Entities.AuditLog>> GetLogsByUserAsync(Guid userId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<IEnumerable<Core.Entities.AuditLog>> GetLogsByActionAsync(string action, DateTime? fromDate = null, DateTime? toDate = null);
        Task<IEnumerable<Core.Entities.AuditLog>> GetEntityLogsAsync(string entityType, Guid entityId);
        Task<int> ClearOldLogsAsync(int daysToKeep);
        Task<IEnumerable<string>> GetDistinctActionsAsync();
        Task<IEnumerable<string>> GetDistinctEntityTypesAsync();
    }

    public interface IHolidayRepository : IRepository<Core.Entities.Holiday>
    {
        Task<bool> IsHolidayAsync(DateTime date);
        Task<IEnumerable<Core.Entities.Holiday>> GetHolidaysByYearAsync(int year);
        Task<IEnumerable<Core.Entities.Holiday>> GetHolidaysByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<IEnumerable<Core.Entities.Holiday>> GetHolidaysByTypeAsync(string holidayType);
        Task<IEnumerable<DateTime>> GetHolidayDatesAsync(DateTime startDate, DateTime endDate);
        Task<bool> AddRecurringHolidayAsync(Core.Entities.Holiday holiday, int yearsToAdd);
    }

    public interface ISystemConfigurationRepository : IRepository<Core.Entities.SystemConfiguration>
    {
        Task<string> GetConfigValueAsync(string configKey);
        Task<Core.Entities.SystemConfiguration> GetConfigAsync(string configKey);
        Task<IEnumerable<Core.Entities.SystemConfiguration>> GetConfigsByCategoryAsync(string category);
        Task<bool> SetConfigValueAsync(string configKey, string configValue);
        Task<int> GetIntConfigAsync(string configKey, int defaultValue = 0);
        Task<decimal> GetDecimalConfigAsync(string configKey, decimal defaultValue = 0);
        Task<bool> GetBoolConfigAsync(string configKey, bool defaultValue = false);
    }

    public interface IPassportHistoryRepository : IRepository<Core.Entities.PassportHistory>
    {
        Task<IEnumerable<Core.Entities.PassportHistory>> GetUserPassportHistoryAsync(Guid userId);
        Task<Core.Entities.PassportHistory> GetActivePassportAsync(Guid userId);
        Task<bool> DeactivateOldPassportsAsync(Guid userId);
        Task<int> GetNextSequenceNumberAsync(Guid userId);
        Task<bool> IsPassportNumberUniqueAsync(string passportNumber);
        Task<Core.Entities.PassportHistory> GetPassportByNumberAsync(string passportNumber);
        Task<IEnumerable<Core.Entities.PassportHistory>> SearchPassportsAsync(string searchTerm);
    }
}