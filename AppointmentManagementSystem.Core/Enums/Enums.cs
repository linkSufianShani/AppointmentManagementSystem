// AppointmentManagementSystem.Core/Enums/Enums.cs
namespace AppointmentManagementSystem.Core.Enums
{
    public enum UserRole
    {
        Citizen = 1,
        TrainingCenter = 2,
        Ministry = 3,
        SuperAdmin = 4,
        OEP = 5
    }

    public enum AppointmentStatus
    {
        Pending = 1,
        Booked = 2,
        Confirmed = 3,
        Completed = 4,
        Cancelled = 5,
        Missed = 6,
        NoShow = 7
    }

    public enum PaymentStatus
    {
        Pending = 1,
        Paid = 2,
        Failed = 3,
        Refunded = 4
    }

    public enum AttendanceStatus
    {
        Present = 1,
        Absent = 2,
        Late = 3
    }

    public enum CertificationStatus
    {
        Pending = 1,
        Passed = 2,
        Failed = 3,
        Certified = 4
    }

    public enum DocumentType
    {
        CNIC = 1,
        Passport = 2,
        TrainingReport = 3,
        Certificate = 4,
        Other = 5
    }

    public enum BiometricType
    {
        First = 1,
        Second = 2
    }

    public enum ContentType
    {
        Video = 1,
        PDF = 2,
        Slide = 3
    }

    public enum PaymentMethod
    {
        JazzCash = 1,
        EasyPaisa = 2,
        BankTransfer = 3
    }
}