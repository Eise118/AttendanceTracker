using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
                    
namespace Demo.Models;

public class UserVM
{
    [Required]
    [StringLength(10)]
    [RegularExpression(@"^\d{2}[A-Z]{3}\d{5}$", ErrorMessage = "Invalid {0}.")]
    [Remote("CheckUserId", "Account", ErrorMessage = "User ID already exists.")]
    public string Id { get; set; }

    [Required]
    [StringLength(50, MinimumLength = 10, ErrorMessage = "Name must be at least 10 characters")]
    public string Name { get; set; }

    [Required]
    [EmailAddress(ErrorMessage = "Invalid Email Address.")]
    [StringLength(100)]
    public string Email { get; set; }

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

    [Required]
    public string Role { get; set; } // "Student", "Teacher", "Admin"

    public IFormFile? Photo { get; set; }
    
    // Student-specific fields
    public int Grade { get; set; }
    public string Stream { get; set; }
    public DateOnly EnrollmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    
    // Teacher-specific fields
    public string Qualification { get; set; }
    public string? Department { get; set; }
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

public class AttendanceVM
{
    public string StudentId { get; set; }
    public ClassroomVM TodaysClass { get; set; }
    public AttendanceRecordVM TodaysAttendance { get; set; }
    public List<AttendanceRecordVM> AttendanceHistory { get; set; } = [];
}

public class AttendanceRecordVM
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; }
    public string? Reason { get; set; }
    public int ClassroomId { get; set; }
    public string SubjectName { get; set; }
}

public class ClassroomVM
{
    public int ClassroomId { get; set; }
    
    [Required]
    public string GradeCode { get; set; }
    
    [Required]
    public int SubjectId { get; set; }
    
    public string SubjectName { get; set; }
    
    [Required]
    public string TeacherId { get; set; }
    
    public string TeacherName { get; set; }
    
    [Required]
    public DateTime Schedule { get; set; }
    
    public string Status { get; set; } = "Active";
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

public class CreateClassroomVM
{
    [Required]
    [Display(Name = "Grade Code")]
    public string GradeCode { get; set; }
    
    [Required]
    [Display(Name = "Subject")]
    public int SubjectId { get; set; }
    
    [Required]
    [Display(Name = "Teacher")]
    public string TeacherId { get; set; }
    
    [Required]
    [Display(Name = "Schedule")]
    public DateTime Schedule { get; set; } = DateTime.Now.AddDays(1);
    
    // For dropdowns
    public List<SelectListItem> AvailableSubjects { get; set; } = [];
    public List<SelectListItem> AvailableTeachers { get; set; } = [];
    
    // For student selection
    public List<string> SelectedStudentIds { get; set; } = [];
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




