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
    // Remove the Remote validation from here - we'll apply it selectively in derived classes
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

// Keep all other existing view models below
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
    public string GradeCode { get; set; } // Add this property to match with the Classroom model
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
    public DateTime ClassTime { get; set; } // Keep for backward compatibility
    
    public string DayOfWeek { get; set; } // Day of the week for the primary schedule
    
    public string Status { get; set; } = "Active";
    
    // New property for multiple schedules
    public List<ClassScheduleVM> Schedules { get; set; } = [];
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
    [Display(Name = "First Class Date")]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; } = DateTime.Now.AddDays(1).Date;

    [Required]
    [Display(Name = "End Class Date")]
    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; } = DateTime.Now.AddDays(1).Date;

    [Required]
    [Display(Name = "Class Time")]
    [DataType(DataType.Time)]
    public TimeSpan ClassTime { get; set; } = new TimeSpan(9, 0, 0); // Default to 9:00 AM
    
    [Display(Name = "Day of Week")]
    public string DayOfWeek { get; set; }



    // For dropdowns
    public List<SelectListItem> AvailableSubjects { get; set; } = [];
    public List<SelectListItem> AvailableTeachers { get; set; } = [];
    
    // For student selection
    public List<string> SelectedStudentIds { get; set; } = [];
    
    [NotMapped]
    public DateTime Schedule 
    { 
        get 
        {
            // Combine StartDate and ClassTime
            return StartDate.Add(ClassTime);
        }
    }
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

// Add this new ViewModel for ClassSchedule
public class ClassScheduleVM
{
    public int Id { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan Duration { get; set; }
    
    // Helper properties
    public string DayName => DayOfWeek.ToString();
    public string StartTimeString => $"{StartTime.Hours:00}:{StartTime.Minutes:00}";
    public string EndTimeString => $"{(StartTime + Duration).Hours:00}:{(StartTime + Duration).Minutes:00}";
}




