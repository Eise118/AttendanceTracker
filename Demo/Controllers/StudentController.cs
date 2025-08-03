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
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        //var userId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(userId))
        {
            return RedirectToAction("Login", "Account");
        }

        return View();
    }

    [HttpPost]
    public IActionResult MarkAttendance(int classroomId, string status)
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        //var studentId = HttpContext.Session.GetString("UserId");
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
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        //var studentId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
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


        // Create AttendanceVM instance instead of anonymous object
        var attendanceVM = new AttendanceVM
        {

            // Map today's class to ClassroomVM
            TodaysClass = todaysClass != null ? new ClassroomVM
            {
                Id = todaysClass.Id,
                Name = todaysClass.Name,
                Period = todaysClass.Period,
                TeacherId = todaysClass.TeacherId,
                TeacherName = todaysClass.Teacher?.Name,
                ClassroomPlace = todaysClass.ClassroomPlace
            } : null,

            // Map today's attendance to AttendanceRecordVM
            TodaysAttendance = todaysAttendance != null ? new AttendanceRecordVM
            {
                Id = todaysAttendance.Id,
                Date = todaysAttendance.Date,
                Status = todaysAttendance.Status,
                ClassroomId = todaysAttendance.ClassroomId,
                ClassroomName = todaysAttendance.Classroom?.Name
            } : null,

            // Map attendance history to list of AttendanceRecordVM
            AttendanceHistory = attendanceHistory.Select(ar => new AttendanceRecordVM
            {
                Id = ar.Id,
                Date = ar.Date,
                Status = ar.Status,
                ClassroomId = ar.ClassroomId,
                ClassroomName = ar.Classroom?.Name
            }).ToList()
        };

        return View(attendanceVM);
    }

    public IActionResult ViewClasses()
    {
        // Fetch courses for the student
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        {
            //var studentId = HttpContext.Session.GetString("UserId");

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

    [HttpGet]
    public IActionResult MarkAttendance(int? classroomId)
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
        }

        // If no specific classroom ID is provided
        if (!classroomId.HasValue)
        {
            // Get today's class for this student
            var todays = DateTime.Today;
            var todaysClass = db.Classrooms
                .Include(c => c.Teacher)
                .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == studentId) &&
                          c.Period.Date == todays)
                .OrderBy(c => c.Period)
                .FirstOrDefault();
                
            // If no class today, redirect to the attendance overview
            if (todaysClass == null)
            {
                TempData["Info"] = "You don't have any classes scheduled for today.";
                return RedirectToAction("ViewAttendance");
            }
            
            classroomId = todaysClass.Id;
        }
        
        // Get the classroom details
        var classroom = db.Classrooms
            .Include(c => c.Teacher)
            .FirstOrDefault(c => c.Id == classroomId.Value);
            
        if (classroom == null)
        {
            TempData["Error"] = "Classroom not found.";
            return RedirectToAction("ViewAttendance");
        }
        
        // Check if student is enrolled in this class
        var isEnrolled = db.ClassroomStudents.Any(cs => 
            cs.StudentId == studentId && cs.ClassroomId == classroomId.Value);
            
        if (!isEnrolled)
        {
            TempData["Error"] = "You are not enrolled in this class.";
            return RedirectToAction("ViewAttendance");
        }
        
        // Check if attendance is already marked
        var today = DateTime.Today;
        var existingRecord = db.AttendanceRecords
            .FirstOrDefault(ar => ar.StudentId == studentId &&
                              ar.ClassroomId == classroomId.Value &&
                              ar.Date.Date == today);
                              
        if (existingRecord != null)
        {
            TempData["Info"] = $"You have already marked your attendance as {existingRecord.Status} for this class today.";
            return RedirectToAction("ViewAttendance");
        }
        
        // Create the view model
        var classroomVM = new ClassroomVM
        {
            Id = classroom.Id,
            Name = classroom.Name,
            Period = classroom.Period,
            TeacherId = classroom.TeacherId,
            TeacherName = classroom.Teacher?.Name,
            ClassroomPlace = classroom.ClassroomPlace
        };
        
        return View(classroomVM);
    }
}
