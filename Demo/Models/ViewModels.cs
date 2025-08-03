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
    [StringLength(50, MinimumLength = 10, ErrorMessage = "Follow IC/Passport Name ")]
    public string Name { get; set; }

    [Required]
    [EmailAddress(ErrorMessage = "Invalid Email Address.")]
    [StringLength(100)]
    public string Email { get; set; }

    [Required]
    [RegularExpression(@"^01\d{8}$", ErrorMessage = "Invalid Phone Number. Format: 0123456789")]
    public string Phone { get; set; } // Format: 0123456789

    [Required]
    [RegularExpression(@"^[MF]$", ErrorMessage = "Select Male or Female")]
    public char Gender { get; set; } // 'M' or 'F'

    [Required]
    [DataType(DataType.Password)]
    [StringLength(20, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 20 characters.")]
    public string Password { get; set; }

    [Required]
    public string Role { get; set; } // "Student", "Teacher", "Admin"

    // For Student and Teacher null field
    public string? CourseId { get; set; } // For students
    public IFormFile? Photo { get; set; }
}

public class UserLoginVM
{
    [Required]
    [StringLength(10)]
    [RegularExpression(@"^\d{2}[A-Z]{3}\d{5}$", ErrorMessage = "Invalid {0}.")]
    public string Id { get; set; }
    [Required]
    [DataType(DataType.Password)]
    [StringLength(20, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 20 characters.")]
    public string Password { get; set; }
    public bool RememberMe { get; set; } = false;
}

public class AttendanceVM
{
    public string StudentId { get; set; }
    public ClassroomVM TodaysClass { get; set; }
    public AttendanceRecordVM TodaysAttendance { get; set; }
    public List<AttendanceRecordVM> AttendanceHistory { get; set; }
}

public class AttendanceRecordVM
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Status { get; set; } // "Present", "Absent", "Late"
    public int ClassroomId { get; set; }
    public string ClassroomName { get; set; }
}
public class ClassroomVM
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; }

    [Required]
    public DateTime Period { get; set; }

    [Required]
    public string TeacherId { get; set; }

    [Required]
    public string TeacherName { get; set; }

    [Required]
    public string ClassroomPlace { get; set; }

    [Required]
    public int CourseId { get; set; }

    [Required, MaxLength(100)]
    public string CourseName { get; set; }
}

public class CourseVM
{
    [Required]
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; }

    [Required, MaxLength(3)]
    public string CourseCode { get; set; }
}

public class CreateClassroomVM
{
    [Required]
    [Display(Name = "Classroom Name")]
    public string Name { get; set; }

    [Required]
    [Display(Name = "Classroom Location")]
    public string ClassroomPlace { get; set; }

    [Required]
    [Display(Name = "Start Date")]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; } = DateTime.Today;
    
    [Required]
    [Display(Name = "Class Time")]
    [DataType(DataType.Time)]
    public DateTime ClassTime { get; set; } = DateTime.Today.AddHours(9); // Default to 9 AM
    
    [Display(Name = "Day of Week")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;
    
    [Required]
    [Display(Name = "Course")]
    public int CourseId { get; set; }
    
    [Required]
    [Display(Name = "Teacher")]
    public string TeacherId { get; set; }
    
    // For dropdown lists
    public List<SelectListItem> AvailableCourses { get; set; } = new();
    public List<SelectListItem> AvailableTeachers { get; set; } = new();
    public List<SelectListItem> DaysOfWeek { get; set; } = new();
    
    // For student selection
    public List<string> SelectedStudentIds { get; set; } = new();
    public List<StudentSelectVM> AvailableStudents { get; set; } = new();
    
    // Preview of generated dates
    public List<DateTime> GeneratedDates { get; set; } = new();
    
    public CreateClassroomVM()
    {
        // Initialize days of week dropdown
        DaysOfWeek = Enum.GetValues<DayOfWeek>().Select(d => new SelectListItem
        {
            Value = ((int)d).ToString(),
            Text = d.ToString()
        }).ToList();
    }
}

public class StudentSelectVM
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public bool IsSelected { get; set; }
}




