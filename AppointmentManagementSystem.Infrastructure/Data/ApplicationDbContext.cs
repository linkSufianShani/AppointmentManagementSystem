// AppointmentManagementSystem.Infrastructure/Data/ApplicationDbContext.cs
using AppointmentManagementSystem.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace AppointmentManagementSystem.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<TrainingCenter> TrainingCenters { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<AppointmentSlot> AppointmentSlots { get; set; }
        public DbSet<Document> Documents { get; set; }
        public DbSet<OEP> OEPs { get; set; }
        public DbSet<TrainingModule> TrainingModules { get; set; }
        public DbSet<TrainingProgress> TrainingProgress { get; set; }
        public DbSet<BiometricLog> BiometricLogs { get; set; }
        public DbSet<Certificate> Certificates { get; set; }
        public DbSet<Assessment> Assessments { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<Holiday> Holidays { get; set; }
        public DbSet<SystemConfiguration> SystemConfigurations { get; set; }
        public DbSet<PassportHistory> PassportHistories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ============ MAP TO SINGULAR TABLE NAMES (MATCH YOUR DATABASE) ============
            modelBuilder.Entity<User>().ToTable("User");
            modelBuilder.Entity<Appointment>().ToTable("Appointment");
            modelBuilder.Entity<TrainingCenter>().ToTable("TrainingCenter");
            modelBuilder.Entity<AppointmentSlot>().ToTable("AppointmentSlot");
            modelBuilder.Entity<Document>().ToTable("Document");
            modelBuilder.Entity<OEP>().ToTable("OEP");
            modelBuilder.Entity<TrainingModule>().ToTable("TrainingModule");
            modelBuilder.Entity<TrainingProgress>().ToTable("TrainingProgress");
            modelBuilder.Entity<BiometricLog>().ToTable("BiometricLog");
            modelBuilder.Entity<Certificate>().ToTable("Certificate");
            modelBuilder.Entity<Assessment>().ToTable("Assessment");
            modelBuilder.Entity<AuditLog>().ToTable("AuditLog");
            modelBuilder.Entity<Holiday>().ToTable("Holiday");
            modelBuilder.Entity<SystemConfiguration>().ToTable("SystemConfiguration");
            modelBuilder.Entity<PassportHistory>().ToTable("PassportHistory");

            // ============ USER CONFIGURATIONS ============
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(u => u.Id);
                entity.HasIndex(u => u.CNIC).IsUnique();
                entity.HasIndex(u => u.PhoneNumber).IsUnique();
                entity.Property(u => u.CNIC).IsRequired().HasMaxLength(15);
                entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
                entity.Property(u => u.PhoneNumber).IsRequired().HasMaxLength(15);
                entity.Property(u => u.Email).HasMaxLength(100);
                entity.Property(u => u.OTP).HasMaxLength(10);
            });

            // ============ TRAINING CENTER CONFIGURATIONS ============
            modelBuilder.Entity<TrainingCenter>(entity =>
            {
                entity.HasKey(tc => tc.Id);
                entity.HasIndex(tc => tc.CenterCode).IsUnique();
                entity.Property(tc => tc.CenterCode).IsRequired().HasMaxLength(20);
                entity.Property(tc => tc.CenterName).IsRequired().HasMaxLength(200);
                entity.Property(tc => tc.City).IsRequired().HasMaxLength(50);
                entity.Property(tc => tc.ContactPerson).HasMaxLength(100);
                entity.Property(tc => tc.ContactPhone).HasMaxLength(15);
                entity.Property(tc => tc.Email).HasMaxLength(100);
                entity.Property(tc => tc.Address).HasMaxLength(500);
                entity.Property(tc => tc.Capacity).HasDefaultValue(50);
                entity.Property(tc => tc.DailyQuota).HasDefaultValue(25);
                entity.Property(tc => tc.CurrentAllocation).HasDefaultValue(0);

                // TrainingCenter -> Approver (User who approved)
                entity.HasOne(tc => tc.Approver)
                    .WithMany()
                    .HasForeignKey(tc => tc.ApprovedBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ APPOINTMENT SLOT CONFIGURATIONS ============
            modelBuilder.Entity<AppointmentSlot>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.HasIndex(a => new { a.TrainingCenterId, a.SlotDate, a.StartTime }).IsUnique();
                entity.Property(a => a.MaxCapacity).HasDefaultValue(1);
                entity.Property(a => a.BookedCount).HasDefaultValue(0);
                entity.Property(a => a.IsActive).HasDefaultValue(true);
                entity.Property(a => a.IsHoliday).HasDefaultValue(false);

                // AppointmentSlot -> TrainingCenter
                entity.HasOne(a => a.TrainingCenter)
                    .WithMany(tc => tc.AppointmentSlots)
                    .HasForeignKey(a => a.TrainingCenterId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ APPOINTMENT CONFIGURATIONS ============
            modelBuilder.Entity<Appointment>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.HasIndex(a => a.AppointmentNumber).IsUnique();
                entity.Property(a => a.AppointmentNumber).IsRequired().HasMaxLength(20);
                entity.Property(a => a.TransactionId).HasMaxLength(100);
                entity.Property(a => a.PaymentMethod).HasMaxLength(50);
                entity.Property(a => a.Amount).HasPrecision(10, 2);
                entity.Property(a => a.Priority).HasDefaultValue(1);
                entity.Property(a => a.IsRetake).HasDefaultValue(false);

                // Unique constraint for active appointments per user
                entity.HasIndex(a => a.UserId)
                    .HasFilter("[StatusId] IN (1,2,3)")
                    .IsUnique();

                // Appointment -> User (Owner)
                entity.HasOne(a => a.User)
                    .WithMany(u => u.Appointments)
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Appointment -> Canceller (User who cancelled)
                entity.HasOne(a => a.Canceller)
                    .WithMany(u => u.CancelledAppointments)
                    .HasForeignKey(a => a.CancelledBy)
                    .OnDelete(DeleteBehavior.Restrict);

                // Appointment -> TrainingCenter
                entity.HasOne(a => a.TrainingCenter)
                    .WithMany(tc => tc.Appointments)
                    .HasForeignKey(a => a.TrainingCenterId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Appointment -> Slot
                entity.HasOne(a => a.Slot)
                    .WithMany(s => s.Appointments)
                    .HasForeignKey(a => a.SlotId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Appointment -> OEP
                entity.HasOne(a => a.OEP)
                    .WithMany(o => o.Appointments)
                    .HasForeignKey(a => a.OEPId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ OEP CONFIGURATIONS ============
            modelBuilder.Entity<OEP>(entity =>
            {
                entity.HasKey(o => o.Id);
                entity.HasIndex(o => o.LicenseNumber).IsUnique();
                entity.Property(o => o.LicenseNumber).IsRequired().HasMaxLength(50);
                entity.Property(o => o.OrganizationName).IsRequired().HasMaxLength(200);
                entity.Property(o => o.ContactPerson).HasMaxLength(100);
                entity.Property(o => o.ContactPhone).HasMaxLength(15);
                entity.Property(o => o.Email).HasMaxLength(100);
                entity.Property(o => o.Address).HasMaxLength(500);
                entity.Property(o => o.IsGovernmentLicensed).HasDefaultValue(true);
                entity.Property(o => o.IsActive).HasDefaultValue(true);

                // OEP -> User (Account owner)
                entity.HasOne(o => o.User)
                    .WithMany()
                    .HasForeignKey(o => o.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ DOCUMENT CONFIGURATIONS ============
            modelBuilder.Entity<Document>(entity =>
            {
                entity.HasKey(d => d.Id);
                entity.Property(d => d.DocumentType).IsRequired().HasMaxLength(50);
                entity.Property(d => d.FileName).IsRequired().HasMaxLength(255);
                entity.Property(d => d.FilePath).IsRequired().HasMaxLength(500);
                entity.Property(d => d.MimeType).HasMaxLength(100);
                entity.Property(d => d.IsVerified).HasDefaultValue(false);
                entity.Property(d => d.IsActive).HasDefaultValue(true);

                entity.HasIndex(d => d.UserId);
                entity.HasIndex(d => d.IsVerified);

                // Document -> User (Owner)
                entity.HasOne(d => d.User)
                    .WithMany(u => u.Documents)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Document -> Verifier (User who verified)
                entity.HasOne(d => d.Verifier)
                    .WithMany(u => u.VerifiedDocuments)
                    .HasForeignKey(d => d.VerifiedBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ CERTIFICATE CONFIGURATIONS ============
            modelBuilder.Entity<Certificate>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.HasIndex(c => c.CertificateNumber).IsUnique();
                entity.Property(c => c.CertificateNumber).IsRequired().HasMaxLength(50);
                entity.Property(c => c.QRCodeUrl).HasMaxLength(500);
                entity.Property(c => c.CertificateUrl).HasMaxLength(500);
                entity.Property(c => c.IssueDate).IsRequired();
                entity.Property(c => c.StatusId).HasDefaultValue(1);

                // Certificate -> User (Owner)
                entity.HasOne(c => c.User)
                    .WithMany(u => u.Certificates)
                    .HasForeignKey(c => c.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Certificate -> Verifier (User who verified)
                entity.HasOne(c => c.Verifier)
                    .WithMany(u => u.VerifiedCertificates)
                    .HasForeignKey(c => c.VerifiedBy)
                    .OnDelete(DeleteBehavior.Restrict);

                // Certificate -> Appointment
                entity.HasOne(c => c.Appointment)
                    .WithMany(a => a.Certificates)
                    .HasForeignKey(c => c.AppointmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Certificate -> TrainingCenter
                entity.HasOne(c => c.TrainingCenter)
                    .WithMany(tc => tc.Certificates)
                    .HasForeignKey(c => c.TrainingCenterId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ ASSESSMENT CONFIGURATIONS ============
            modelBuilder.Entity<Assessment>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.Property(a => a.Score).HasPrecision(5, 2);
                entity.Property(a => a.IsRetakeAllowed).HasDefaultValue(true);
                entity.Property(a => a.MaxRetakes).HasDefaultValue(3);
                entity.Property(a => a.CurrentRetake).HasDefaultValue(0);

                // Assessment -> Appointment
                entity.HasOne(a => a.Appointment)
                    .WithMany(ap => ap.Assessments)
                    .HasForeignKey(a => a.AppointmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Assessment -> User
                entity.HasOne(a => a.User)
                    .WithMany()
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ BIOMETRIC LOG CONFIGURATIONS ============
            modelBuilder.Entity<BiometricLog>(entity =>
            {
                entity.HasKey(b => b.Id);
                entity.Property(b => b.BiometricType).HasMaxLength(20);
                entity.Property(b => b.Location).HasMaxLength(500);
                entity.Property(b => b.DeviceId).HasMaxLength(100);
                entity.Property(b => b.IsVerified).HasDefaultValue(false);

                // BiometricLog -> Appointment
                entity.HasOne(b => b.Appointment)
                    .WithMany(a => a.BiometricLogs)
                    .HasForeignKey(b => b.AppointmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                // BiometricLog -> User
                entity.HasOne(b => b.User)
                    .WithMany()
                    .HasForeignKey(b => b.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ TRAINING MODULE CONFIGURATIONS ============
            modelBuilder.Entity<TrainingModule>(entity =>
            {
                entity.HasKey(t => t.Id);
                entity.HasIndex(t => t.ModuleCode).IsUnique();
                entity.Property(t => t.ModuleCode).IsRequired().HasMaxLength(20);
                entity.Property(t => t.Title).IsRequired().HasMaxLength(200);
                entity.Property(t => t.Description).HasMaxLength(1000);
                entity.Property(t => t.ContentType).HasMaxLength(20);
                entity.Property(t => t.ContentUrl).HasMaxLength(500);
                entity.Property(t => t.IsMandatory).HasDefaultValue(true);
                entity.Property(t => t.IsActive).HasDefaultValue(true);

                // TrainingModule -> Creator (User)
                entity.HasOne(t => t.Creator)
                    .WithMany()
                    .HasForeignKey(t => t.CreatedBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ TRAINING PROGRESS CONFIGURATIONS ============
            modelBuilder.Entity<TrainingProgress>(entity =>
            {
                entity.HasKey(t => t.Id);
                entity.HasIndex(t => new { t.AppointmentId, t.ModuleId }).IsUnique();
                entity.Property(t => t.ProgressPercentage).HasPrecision(5, 2).HasDefaultValue(0);
                entity.Property(t => t.IsCompleted).HasDefaultValue(false);

                // TrainingProgress -> Appointment
                entity.HasOne(t => t.Appointment)
                    .WithMany(a => a.TrainingProgresses)
                    .HasForeignKey(t => t.AppointmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                // TrainingProgress -> Module
                entity.HasOne(t => t.Module)
                    .WithMany(m => m.TrainingProgresses)
                    .HasForeignKey(t => t.ModuleId)
                    .OnDelete(DeleteBehavior.Restrict);

                // TrainingProgress -> User
                entity.HasOne(t => t.User)
                    .WithMany()
                    .HasForeignKey(t => t.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ AUDIT LOG CONFIGURATIONS ============
            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.Property(a => a.Action).IsRequired().HasMaxLength(100);
                entity.Property(a => a.EntityType).HasMaxLength(50);
                entity.Property(a => a.IPAddress).HasMaxLength(50);
                entity.Property(a => a.UserAgent).HasMaxLength(500);
                entity.Property(a => a.OldValues).HasMaxLength(4000);
                entity.Property(a => a.NewValues).HasMaxLength(4000);

                entity.HasIndex(a => a.Timestamp);
                entity.HasIndex(a => a.EntityType);
                entity.HasIndex(a => a.EntityId);

                // AuditLog -> User
                entity.HasOne(a => a.User)
                    .WithMany(u => u.AuditLogs)
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ HOLIDAY CONFIGURATIONS ============
            modelBuilder.Entity<Holiday>(entity =>
            {
                entity.HasKey(h => h.Id);
                entity.Property(h => h.Name).IsRequired().HasMaxLength(100);
                entity.Property(h => h.Description).HasMaxLength(500);
                entity.Property(h => h.HolidayType).HasMaxLength(50);
                entity.Property(h => h.IsRecurring).HasDefaultValue(false);
                entity.HasIndex(h => h.HolidayDate);

                // Holiday -> Creator (User)
                entity.HasOne(h => h.Creator)
                    .WithMany()
                    .HasForeignKey(h => h.CreatedBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ PASSPORT HISTORY CONFIGURATIONS ============
            modelBuilder.Entity<PassportHistory>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.PassportNumber).IsRequired().HasMaxLength(50);
                entity.Property(p => p.Country).HasMaxLength(100);
                entity.Property(p => p.IsActive).HasDefaultValue(true);
                entity.Property(p => p.SequenceNumber).HasDefaultValue(1);
                entity.HasIndex(p => p.PassportNumber);
                entity.HasIndex(p => new { p.UserId, p.IsActive });

                // PassportHistory -> User (Owner)
                entity.HasOne(p => p.User)
                    .WithMany(u => u.PassportHistories)
                    .HasForeignKey(p => p.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // PassportHistory -> Creator (User who created)
                entity.HasOne(p => p.Creator)
                    .WithMany()
                    .HasForeignKey(p => p.CreatedBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ============ SYSTEM CONFIGURATION CONFIGURATIONS ============
            modelBuilder.Entity<SystemConfiguration>(entity =>
            {
                entity.HasKey(s => s.Id);
                entity.HasIndex(s => s.ConfigKey).IsUnique();
                entity.Property(s => s.ConfigKey).IsRequired().HasMaxLength(100);
                entity.Property(s => s.Category).HasMaxLength(50);
                entity.Property(s => s.Description).HasMaxLength(500);
                entity.Property(s => s.IsActive).HasDefaultValue(true);
            });
        }
    }
}