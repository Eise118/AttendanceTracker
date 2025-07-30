using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Demo.Controllers;

[Authorize(Roles = "Student")]
public class StudentController : Controller
{
    private readonly DB db;

    public StudentController(DB db)
    {
        this.db = db;
    }

    public IActionResult Index()
    {
        var userId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login", "Account");
        }

        return View();
    }

    [HttpPost]
    public IActionResult MarkAttendance(int classroomId, string status)
    {
        var studentId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
        }

        // Check if attendance already marked
        var today = DateTime.Today;
        var existingRecord = db.AttendanceRecords
            .FirstOrDefault(ar => ar.StudentId == studentId &&
                                ar.ClassroomId == classroomId &&
                                ar.Date.Date == today);

        if (existingRecord != null)
        {
            // Update existing record
            existingRecord.Status = status;
        }
        else
        {
            // Create new record
            var newRecord = new DB.AttendanceRecord
            {
                StudentId = studentId,
                ClassroomId = classroomId,
                Date = DateTime.Now,
                Status = status
            };
            db.AttendanceRecords.Add(newRecord);
        }

        db.SaveChanges();
        TempData["Success"] = "Attendance marked successfully!";
        return RedirectToAction("ViewAttendance");
    }

    public IActionResult ViewAttendance()
    {
        // Get student ID from session
        var studentId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
        }

        // Get student with course info
        var student = db.Students
            .Include(s => s.Course)
            .FirstOrDefault(s => s.Id == studentId);

        if (student == null)
        {
            return NotFound();
        }

        // Get today's classes for this student
        var today = DateTime.Today;
        var todaysClass = db.Classrooms
            .Include(c => c.Teacher)
            .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == studentId) &&
                       c.Period.Date == today)
            .FirstOrDefault();

        // Get attendance records for this student
        var attendanceHistory = db.AttendanceRecords
            .Include(ar => ar.Classroom)
            .Where(ar => ar.StudentId == studentId)
            .OrderByDescending(ar => ar.Date)
            .Take(10) // Get the 10 most recent records
            .ToList();

        // Check if student has marked attendance for today's class
        var todaysAttendance = attendanceHistory
            .FirstOrDefault(ar => ar.Date.Date == today &&
                                (todaysClass != null && ar.ClassroomId == todaysClass.Id));

        // Create view model with all needed data
        var viewModel = new
        {
            Student = student,
            TodaysClass = todaysClass,
            TodaysAttendance = todaysAttendance,
            AttendanceHistory = attendanceHistory
        };

        return View(viewModel);
    }

    public IActionResult ViewClasses()
    {
        // Fetch courses for the student
        //var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        {
            var studentId = HttpContext.Session.GetString("UserId");

            Console.WriteLine($"User.Identity.Name: {studentId}");
            Console.WriteLine($"User.Identity.IsAuthenticated: {User.Identity.IsAuthenticated}");
            Console.WriteLine($"Is Student Role: {User.IsInRole("Student")}");

            if (string.IsNullOrEmpty(studentId))
            {
                return RedirectToAction("Login", "Account");
            }

            var classroomVMs = db.Classrooms
                .Include(c => c.Teacher)
                .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == studentId))
                .Select(c => new ClassroomVM
                {
                    Id = c.Id,
                    Name = c.Name,
                    Period = c.Period,
                    TeacherId = c.TeacherId,
                    TeacherName = c.Teacher.Name
                })
                .ToList();

            return View(classroomVMs);
        }

    }

}
