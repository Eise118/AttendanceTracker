using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Demo.Models;

// ==================== USER SIGNUP & PROFILE ====================

// Base class for user sign up
public abstract class BaseUserVM
{
    [Required]
    [StringLength(10)]
    [RegularExpression(@"^\d{2}[A-Z]{3}\d{5}$", ErrorMessage = "Invalid {0}. Format: 2 digits, 3 uppercase letters, 5 digits")]
    [Remote("CheckUserId", "Admin", ErrorMessage = "User ID already exists.")]
    public string Id { get; set; }

    [Required]
    [StringLength(50, MinimumLength = 10, ErrorMessage = "Name must be at least 10 characters")]
    public string Name { get; set; }

    [Required]
    [EmailAddress(ErrorMessage = "Invalid Email Address.")]
    [StringLength(100)]
    public string Email { get; set; }

    [Required]
    [Range(1, 99, ErrorMessage = "Age must be between 1 and 99.")]
    public int Age { get; set; }

    [Required]
    [RegularExpression(@"^01\d{8}$", ErrorMessage = "Invalid Phone Number. Format: 0123456789")]
    public string Phone { get; set; }

    [Required]
    [RegularExpression(@"^[MF]$", ErrorMessage = "Select Male or Female")]
    public char Gender { get; set; } // 'M' or 'F'

    [Required]
    [DataType(DataType.Password)]
    [StringLength(20, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 20 characters.")]
    public string Password { get; set; }

    public IFormFile? Photo { get; set; }

    [Required]
    public string Role { get; set; }
}

// Student sign up
public class StudentSignUpVM : BaseUserVM
{
    [Required]
    [Range(7, 12, ErrorMessage = "Grade must be between 7 and 12")]
    public int Grade { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateOnly EnrollmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required]
    [RegularExpression(@"^01\d{8}$", ErrorMessage = "Invalid Parent Phone Number. Format: 0123456789")]
    public string ParentPhone { get; set; }

    [Required]
    [EmailAddress(ErrorMessage = "Invalid Parent Email Address.")]
    public string ParentEmail { get; set; }
}

// Teacher sign up
public class TeacherSignUpVM : BaseUserVM
{
    [Display(Name = "Qualifications")]
    public string Qualification { get; set; } = "";

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Remote("CheckUserEmail", "Admin", ErrorMessage = "Email already exists.")]
    public new string Email { get; set; }
}

// Admin sign up
public class AdminSignUpVM : BaseUserVM
{
    [Remote("CheckUserEmail", "Admin", ErrorMessage = "Email already exists.")]
    public new string Email { get; set; }

    public string? Qualifications { get; set; }

}

//// Qualification item for teacher
//public class QualificationItem
//{
//    public string Name { get; set; } = "";
//    public string? Institution { get; set; }
//    public int? Year { get; set; }

//    public override string ToString()
//    {
//        if (!string.IsNullOrEmpty(Institution) && Year.HasValue)
//            return $"{Name} ({Institution}, {Year})";
//        else if (!string.IsNullOrEmpty(Institution))
//            return $"{Name} ({Institution})";
//        else if (Year.HasValue)
//            return $"{Name} ({Year})";
//        else
//            return Name;
//    }
//}

// Login view model
public class UserLoginVM
{
    [Required]
    public string Id { get; set; }

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; }

    public bool RememberMe { get; set; } = false;
}

// View model for Reset Password(new)
public class ResetPasswordVM
{
    [StringLength(100)]
    [EmailAddress]
    public string Email { get; set; } = "";
}

// View model for Update Profile
public class UpdatePasswordVM
{
    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Current Password")]
    public string Current { get; set; }
    [Required]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string New { get; set; }
    [Required]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    [Compare("New", ErrorMessage = "New password and confirmation password do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    public string Confirm { get; set; }
}

public class UpdateProfileVM
{
    public string Email { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Name must be between 3 and 50 characters.")]
    public string Name { get; set; }

    public IFormFile? Photo { get; set; }
    public string? PhotoURL { get; set; }

    // Student-specific fields
    public int? Grade { get; set; }

    [RegularExpression(@"^01\d{8}$", ErrorMessage = "Invalid Phone Number. Format: 0123456789")]
    public string Phone { get; set; }

    [RegularExpression(@"^01\d{8}$", ErrorMessage = "Invalid Parent Phone Number. Format: 0123456789")]
    public string? ParentPhone { get; set; }

    [EmailAddress(ErrorMessage = "Invalid Parent Email Address.")]
    public string? ParentEmail { get; set; }

    // Teacher-specific fields
    public string? Department { get; set; }
    public string? Qualifications { get; set; }
    public string? ClassroomCode { get; set; }
}

public class ForgotPasswordVM
{
    [Required(ErrorMessage = "Email address is required")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    public string Email { get; set; }
}

public class ResetPasswordWithTokenVM
{
    [Required]
    public string Token { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; }

    [Required]
    [DataType(DataType.Password)]
    [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; }
}

// ==================== USER MANAGEMENT ====================

public class UserManagementVM
{
    public List<UserSummaryVM> Admins { get; set; } = [];
    public List<UserSummaryVM> Teachers { get; set; } = [];
    public List<UserSummaryVM> Students { get; set; } = [];
    public int AdminCount { get; set; }
    public int TeacherCount { get; set; }
    public int StudentCount { get; set; }
}

public class UserSummaryVM
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string Role { get; set; }
    public string Status { get; set; }
    public int Age { get; set; }
    public string? Department { get; set; }
    public string? Qualifications { get; set; }
    public int? Grade { get; set; }
}

//public class UserDetailsVM
//{
//    public string Id { get; set; }
//    public string Name { get; set; }
//    public string Email { get; set; }
//    public string Role { get; set; }
//    public string Status { get; set; }
//    public int Age { get; set; }
//    public string Phone { get; set; }
//    public char Gender { get; set; }
//    public string? PhotoPath { get; set; }
//    public List<string>? AdminPermissions { get; set; }
//    public string? Department { get; set; }
//    public string? Qualifications { get; set; }
//    public int? Grade { get; set; }
//    public DateOnly? EnrollmentDate { get; set; }
//    public string? ParentPhone { get; set; }
//    public string? ParentEmail { get; set; }
//    public string? ClassroomCode { get; set; }
//}

public class EditUserVM
{
    public string Id { get; set; }

    [Required]
    [StringLength(50, MinimumLength = 10, ErrorMessage = "Name must be at least 10 characters")]
    public string Name { get; set; }

    [Required]
    [EmailAddress(ErrorMessage = "Invalid Email Address.")]
    [StringLength(100)]
    public string Email { get; set; }

    [Required]
    [Range(1, 99, ErrorMessage = "Age must be between 1 and 99.")]
    public int Age { get; set; }

    [Required]
    [RegularExpression(@"^01\d{8}$", ErrorMessage = "Invalid Phone Number. Format: 0123456789")]
    public string Phone { get; set; }

    [Required]
    [RegularExpression(@"^[MF]$", ErrorMessage = "Select Male or Female")]
    public char Gender { get; set; }


    public string Status { get; set; } = "Active";
    public string Role { get; set; }
    public string? PhotoURL { get; set; } // Add this property

    public int? Department { get; set; }
    public string? Qualifications { get; set; }
    public int? Grade { get; set; }
    public DateOnly? EnrollmentDate { get; set; }
    public string? ParentPhone { get; set; }
    public string? ParentEmail { get; set; }
    public int? CurrentClassroomId { get; set; }

}

public class UserListViewModel
{
    public string Role { get; set; }
    public string RoleTitle { get; set; }
    public List<UserSummaryVM> Users { get; set; } = new List<UserSummaryVM>();
    public List<Term> Terms { get; set; } = new List<Term>();
    public List<Classroom> Classrooms { get; set; } = new List<Classroom>();
    public List<string> Departments { get; set; } = new List<string>();
}
// ==================== CLASSROOM & STUDENT ====================

public class ClassroomVM
{
    public int ClassroomId { get; set; }
    public string GradeCode { get; set; }
    public int SubjectId { get; set; }
    public string SubjectName { get; set; }
    public string TeacherId { get; set; }
    public string TeacherName { get; set; }
    public int AcademicYear { get; set; }
    public DateTime ClassTime { get; set; }
    public string DayOfWeek { get; set; }
    public string Status { get; set; }
    public List<ClassScheduleVM> Schedules { get; set; } = [];
    public List<StudentVM> EnrolledStudents { get; set; } = [];
}

public class StudentVM
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public int Grade { get; set; }
    public DateOnly EnrollmentDate { get; set; }
    public string Status { get; set; }

}

public class StudentSelectVM
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string? Email { get; set; }
    public int Grade { get; set; }
    public DateOnly EnrollmentDate { get; set; }
    public string Status { get; set; }
    public bool IsSelected { get; set; }
}

// ==================== SCHEDULE & SESSION ====================

public class ClassScheduleVM
{
    public int Id { get; set; }
    public DayOfWeek DayOfWeek { get; set; }

    public TimeSpan StartTime { get; set; }

    public TimeSpan EndTime { get; set; }

    public string SubjectName { get; set; } = "";
    public string TeacherName { get; set; } = "";
    public string TermName { get; set; } = "";
    public string Status { get; set; } = "Active";
    public string ClassroomGradeCode { get; set; } = "";
    public DateTime? SessionDate { get; set; }
    public bool IsSpecialSession { get; set; } = false;
}


public class UniqueClassSessionVM
{
    public int Id { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string SubjectName { get; set; } = "";
    public string TeacherName { get; set; } = "";
}

public class CreateClassroomVM
{
    [Required]
    [Display(Name = "GradeCode")]
    [RegularExpression(@"^\d{1,2}[A-G]$", ErrorMessage = "Grade code must be in format like '7A', '8B', etc.")]
    public string GradeCode { get; set; }

    [Required]
    [Display(Name = "Academic Year")]
    public int AcademicYear { get; set; }

    public List<string> SelectedStudentIds { get; set; } = [];
    public List<SelectListItem> AvailableYears { get; set; } = [];
}

public class AddStudentsToClassroomVM
{
    public int ClassroomId { get; set; }
    public string GradeCode { get; set; }
    public int AcademicYear { get; set; }
    public int CurrentStudentsCount { get; set; }
    public List<StudentSelectVM> AvailableStudents { get; set; } = [];
    public List<string> SelectedStudentIds { get; set; } = [];
    public List<int> AvailableGrades { get; set; } = [];
}

// ==================== TERM ====================

// Add IsActive property to TermVM in ViewModels.cs
public class TermVM
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; }

    public int ClassScheduleCount { get; set; }

}

public class CreateTermVM
{
    [Required]
    [RegularExpression(@"^.+\s\d{4}$", ErrorMessage = "Term name must end with a 4-digit year (e.g., 'Semester 1 2025').")]
    public string Name { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; }
}

// ==================== SCHEDULE CREATION & EDIT ====================

public class CreateClassScheduleVM
{
    [Required]
    public int TermId { get; set; }

    [Required]
    public int ClassroomId { get; set; }

    [Required]
    public int SubjectId { get; set; }

    [Required]
    public string TeacherId { get; set; }

    [Required]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }

    public bool GenerateSessions { get; set; } = true;

    public List<SelectListItem> AvailableTerms { get; set; } = [];
    public List<SelectListItem> AvailableClassrooms { get; set; } = [];
    public List<SelectListItem> AvailableSubjects { get; set; } = [];
    public List<SelectListItem> AvailableTeachers { get; set; } = [];
}

public class CreateUniqueClassSessionVM
{
    [Required]
    public int ClassroomId { get; set; }

    [Required]
    public int SubjectId { get; set; }

    [Required]
    public string TeacherId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime SessionDate { get; set; } = DateTime.Today;

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }

    public List<SelectListItem> AvailableClassrooms { get; set; } = [];
    public List<SelectListItem> AvailableSubjects { get; set; } = [];
    public List<SelectListItem> AvailableTeachers { get; set; } = [];
}


public class EditClassScheduleVM
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Academic Term")]
    public int TermId { get; set; }

    public int ClassroomId { get; set; }
    public string ClassroomName { get; set; } = "";

    [Required]
    [Display(Name = "Subject")]
    public int SubjectId { get; set; }

    [Required]
    [Display(Name = "Teacher")]
    public string TeacherId { get; set; } = "";

    [Required]
    [Display(Name = "Day of Week")]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    [Display(Name = "Start Time")]
    public TimeSpan StartTime { get; set; }

    [Required]
    [Display(Name = "End Time")]
    public TimeSpan EndTime { get; set; }

    public string Status { get; set; } = "Active";
    public bool UpdateSessions { get; set; } = true;
    public List<SelectListItem> AvailableTerms { get; set; } = [];
    public List<SelectListItem> AvailableSubjects { get; set; } = [];
    public List<SelectListItem> AvailableTeachers { get; set; } = [];
}

// ==================== SUBJECT ====================

public class SubjectVM
{
    public int SubjectId { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Subject name must be between 3 and 100 characters")]
    [Display(Name = "Subject Name")]
    public string Name { get; set; }

    [Required]
    public int DepartmentId { get; set; }

    public string DepartmentName { get; set; }
}

public class DepartmentVM
{
    public int DepartmentId { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Department name must be between 3 and 100 characters")]
    public string Name { get; set; }

    public int SubjectCount { get; set; }
}


// ==================== SESSION MANAGEMENT ====================

public class ManageSessionVM
{
    public int SessionId { get; set; }
    public int ClassroomId { get; set; }
    public string ClassroomName { get; set; } = "";
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = "";
    public string TeacherId { get; set; } = "";
    public string TeacherName { get; set; } = "";
    public DateOnly SessionDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public bool IsCancelled { get; set; }
    public string? CancellationReason { get; set; }
}

// ==================== ATTENDANCE ====================

public class AttendanceRecordVM
{
    [Required]
    public int Id { get; set; }
    [Required]
    public DateTime Date { get; set; }
    [Required]
    public string Status { get; set; }
    public string? Reason { get; set; }
    [Required]
    public int ClassroomId { get; set; }
    [Required]
    public string SubjectName { get; set; }
    [Required]
    public string GradeCode { get; set; }
}

public class AttendanceVM
{
    public string StudentId { get; set; }
    public ClassroomVM TodaysClass { get; set; }
    public AttendanceRecordVM TodaysAttendance { get; set; }
    public List<AttendanceRecordVM> AttendanceHistory { get; set; } = [];
}

public class MarkAttendanceVM
{
    [Required]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "Attendance code must be 6 characters")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Attendance code only contain 6 digit numbers")]
    public string AttendanceCode { get; set; }
}

public class AttendanceCodeVM
{
    public int SessionId { get; set; }
    public string Code { get; set; } = "";
    public DateTime ExpirationTime { get; set; }
}

// ==================== ATTENDANCE SUMMARY & DETAILS ====================

public class ClassAttendanceSummaryVM
{

    public int ClassroomId { get; set; }
    public string GradeCode { get; set; }
    public string SubjectName { get; set; }
    public int TotalSessions { get; set; }
    public int PresentCount { get; set; }
    public int LateCount { get; set; }
    public int AbsentCount { get; set; }
    public double AttendancePercentage { get; set; }

    public string AttendanceStatus
    {
        get
        {
            if (AttendancePercentage >= 80) return "good";
            if (AttendancePercentage >= 60) return "warning";
            return "danger";
        }
    }
}

public class AttendanceRecordDetailVM
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; }
    public string Reason { get; set; }
    public int ClassroomId { get; set; }
    public string SubjectName { get; set; }
    public string GradeCode { get; set; }
    public string TeacherName { get; set; }
    public string SessionPeriod { get; set; }
}

public class StudentAttendanceOverviewVM
{
    public List<ClassAttendanceSummaryVM> ClassAttendanceSummaries { get; set; } = [];
    public List<AttendanceRecordDetailVM> DetailedAttendanceRecords { get; set; } = [];
}

// ==================== CLASS SESSION DETAILS ====================

public partial class ClassSessionDetailVM
{
    public int SessionId { get; set; }
    public int ClassroomId { get; set; }
    public string GradeCode { get; set; } = "";
    public DateOnly SessionDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string SubjectName { get; set; } = "";
    public int SubjectId { get; set; }
    public bool IsCancelled { get; set; }
    public string? CancellationReason { get; set; }
    public bool HasAttendanceRecords { get; set; }
    public string Status => GetSessionStatus();
    public string TimeDisplay => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";

    public string GetSessionStatus()
    {
        var now = DateTime.Now.TimeOfDay;
        var today = DateOnly.FromDateTime(DateTime.Now);

        if (SessionDate > today)
            return "Upcoming";
        if (SessionDate < today)
            return "Past";
        if (IsCancelled)
            return "Cancelled";
        if (now < StartTime)
            return "Today";
        if (now >= StartTime && now <= EndTime)
            return "In Progress";
        return "Completed";
    }
}

public partial class ClassSessionDetailVM
{
    public Dictionary<string, int> AttendanceStats { get; set; } = [];
}

// ==================== TEACHER SESSIONS & ATTENDANCE ====================

public class TeacherClassSessionsVM
{
    public List<ClassSessionDetailVM> UpcomingAndCurrentSessions { get; set; } = [];
    public List<ClassSessionDetailVM> PreviousSessions { get; set; } = [];
    public DateTime CurrentDateTime { get; set; } = DateTime.Now;
}

public class ManageAttendanceVM
{
    public int SessionId { get; set; }
    public int ClassroomId { get; set; }
    public string GradeCode { get; set; } = "";
    public DateOnly SessionDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string SubjectName { get; set; } = "";
    public List<StudentAttendanceVM> Students { get; set; } = [];
    public string AttendanceCode { get; set; } = "";
    public bool HasActiveCode { get; set; }
    public bool IsCodeExpired { get; set; }
    public DateTime CodeExpirationTime { get; set; }
    public bool CanGenerateCode { get; set; }
    public bool IsSessionActive => SessionDate == DateOnly.FromDateTime(DateTime.Now) &&
                                  DateTime.Now.TimeOfDay >= StartTime &&
                                  DateTime.Now.TimeOfDay <= EndTime;
    public bool ShowPhotos { get; set; } = false;
}

public class StudentAttendanceVM
{
    public string StudentId { get; set; } = "";
    public string Name { get; set; } = "";
    public string? PhotoURL { get; set; } // Add photo URL property
    public string AttendanceStatus { get; set; } = "Absent";
    public DateTime? TimeRecorded { get; set; }
    public string? Remarks { get; set; }
    public bool IsEditable { get; set; } = true;
    public bool ShowPhoto { get; set; } = false; 

}

public class CheckAttendanceVM
{
    public Dictionary<DateTime, List<ClassSessionDetailVM>> GroupedSessions { get; set; } = [];
    public DateOnly CurrentDate { get; set; }
}

public class AttendanceDetailsVM
{
    public int SessionId { get; set; }
    public int ClassroomId { get; set; }
    public string GradeCode { get; set; } = "";
    public DateOnly SessionDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string SubjectName { get; set; } = "";
    public List<StudentAttendanceVM> Students { get; set; } = [];
    public Dictionary<string, int> Stats { get; set; } = [];
}

// =================== DONATION ====================

public class DonationVM
{
    [Required]
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; }

    [Required]
    [EmailAddress(ErrorMessage = "Invalid Email Address.")]
    [StringLength(100)]
    public string Email { get; set; }

    [Required]
    [Range(1, 10000, ErrorMessage = "Amount must be between 1 and 10,000.")]
    public decimal Amount { get; set; }

    public DateTime Date { get; set; } = DateTime.UtcNow;

}