using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Demo.Models;

// Base class for foundation for the sign up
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

// Student-specific view model - No email uniqueness validation
public class StudentSignUpVM : BaseUserVM
{
    [Required]
    [Range(7, 12, ErrorMessage = "Grade must be between 1 and 12")]
    public int Grade { get; set; }
    
    [Required]
    [RegularExpression("^[A-G]$", ErrorMessage = "Stream must be a letter between A and G.")]

    public string Stream { get; set; }
    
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

// Teacher-specific view model - Apply email uniqueness validation
public class TeacherSignUpVM : BaseUserVM
{
    [Display(Name = "Qualifications")]
    public string Qualification { get; set; } = "";
    
    public string? Department { get; set; }
    
    // Add email uniqueness validation for teachers
    [Remote("CheckUserEmail", "Admin", ErrorMessage = "Email already exists.")]
    public new string Email { get; set; }

}

public class QualificationItem
{
    public string Name { get; set; } = "";
    public string? Institution { get; set; }
    public int? Year { get; set; }

    public override string ToString()
    {
        if (!string.IsNullOrEmpty(Institution) && Year.HasValue)
            return $"{Name} ({Institution}, {Year})";
        else if (!string.IsNullOrEmpty(Institution))
            return $"{Name} ({Institution})";
        else if (Year.HasValue)
            return $"{Name} ({Year})";
        else
            return Name;
    }
}



// Admin-specific view model - Apply email uniqueness validation
public class AdminSignUpVM : BaseUserVM
{
    // Add email uniqueness validation for admins
    [Remote("CheckUserEmail", "Admin", ErrorMessage = "Email already exists.")]

    public new string Email { get; set; }
}

public class UserLoginVM
{
    [Required]
    public string Id { get; set; }
    
    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; }
    
    public bool RememberMe { get; set; } = false;
}


public class AttendanceRecordVM
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; }
    public string? Reason { get; set; }
    public int ClassroomId { get; set; }
    public string SubjectName { get; set; }
    public string GradeCode { get; set; } // Add this property to match with the Classroom model
}

public class AttendanceVM
{
    public string StudentId { get; set; }
    public ClassroomVM TodaysClass { get; set; }
    public AttendanceRecordVM TodaysAttendance { get; set; }
    public List<AttendanceRecordVM> AttendanceHistory { get; set; } = [];
}


public class SubjectVM
{
    public int SubjectId { get; set; }
    
    [Required]
    public string Name { get; set; }
    
    [Required]
    public string SubjectCode { get; set; }
    
    [Required]
    public string Department { get; set; }
}



public class StudentSelectVM
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string? Email { get; set; }
    public int Grade { get; set; }
    public string Stream { get; set; }
    public DateOnly EnrollmentDate { get; set; }
    public bool IsSelected { get; set; }
}

// View model for displaying classroom details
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

// View model for displaying class schedule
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
// View model for creating a new classroom
public class CreateClassroomVM
{
    [Required]
    [Display(Name = "GradeCode")]
    [RegularExpression(@"^\d{1,2}[A-G]$", ErrorMessage = "Grade code must be in format like '7A', '8B', etc.")]
    public string GradeCode { get; set; }

    [Required]
    [Display(Name = "Academic Year")]
    public int AcademicYear { get; set; }

    // Selected students to be enrolled in this class
    public List<string> SelectedStudentIds { get; set; } = [];
    public List<SelectListItem> AvailableYears { get; set; } = [];

}

// View model for displaying student information
public class StudentVM
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public int Grade { get; set; }
    public string Stream { get; set; }
    public DateOnly EnrollmentDate { get; set; }
}

// View model for managing terms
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

// Create Term View Model
public class CreateTermVM
{
    [Required]
    public string Name { get; set; }
    
    [Required]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; }
    
    [Required]
    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; }
}

// View model for creating class schedules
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
    
    // dropdowns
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
    public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0);
    
    [Required]
    public TimeSpan EndTime { get; set; } = new TimeSpan(10, 0, 0);
    
    
    // Lists for dropdowns
    public List<SelectListItem> AvailableClassrooms { get; set; } = [];
    public List<SelectListItem> AvailableSubjects { get; set; } = [];
    public List<SelectListItem> AvailableTeachers { get; set; } = [];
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
    public List<string> AvailableStreams { get; set; } = [];
}

// View model for editing a class schedule
public class EditClassScheduleVM
{
    public int Id { get; set; }
    public int TermId { get; set; }
    public int ClassroomId { get; set; }
    public string ClassroomName { get; set; } = "";
    public int SubjectId { get; set; }
    public string TeacherId { get; set; } = "";
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string Status { get; set; } = "Active";
    public bool UpdateSessions { get; set; } = true;
    
    public List<SelectListItem> AvailableTerms { get; set; } = [];
    public List<SelectListItem> AvailableSubjects { get; set; } = [];
    public List<SelectListItem> AvailableTeachers { get; set; } = [];
}











