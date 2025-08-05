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
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var student = db.Students.FirstOrDefault(s => s.Id == studentId);
        
        if (student == null)
            return RedirectToAction("Login", "Account");
            
        ViewBag.Student = student;
        
        // Get today's classes
        var today = DateTime.Today;
        var classes = db.Classrooms
            .Include(c => c.Subject)
            .Include(c => c.Teacher)
            .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == studentId) 
                     && c.Schedule.Date == today
                     && c.status == "Active")
            .ToList();
            
        return View(classes);
    }

    public IActionResult ViewClasses()
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
        }

        var classroomVMs = db.Classrooms
            .Include(c => c.Teacher)
            .Include(c => c.Subject)
            .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == studentId) 
                     && c.status == "Active")
            .Select(c => new ClassroomVM
            {
                ClassroomId = c.ClassroomId,
                GradeCode = c.GradeCode,
                SubjectId = c.SubjectId,
                SubjectName = c.Subject.Name,
                TeacherId = c.TeacherId,
                TeacherName = c.Teacher.Name,
                Schedule = c.Schedule
            })
            .ToList();

        return View(classroomVMs);
    }

    public IActionResult ViewAttendance()
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
        }

        var today = DateTime.Today;
        var todaysClass = db.Classrooms
            .Include(c => c.Teacher)
            .Include(c => c.Subject)
            .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == studentId) 
                     && c.Schedule.Date == today
                     && c.status == "Active")
            .FirstOrDefault();

        var attendanceHistory = db.AttendanceRecords
            .Include(ar => ar.Classroom)
            .ThenInclude(c => c.Subject)
            .Where(ar => ar.StudentId == studentId)
            .OrderByDescending(ar => ar.Date)
            .Take(10)
            .ToList();

        var todaysAttendance = attendanceHistory
            .FirstOrDefault(ar => ar.Date.Date == today &&
                              (todaysClass != null && ar.ClassroomId == todaysClass.ClassroomId));

        var attendanceVM = new AttendanceVM
        {
            StudentId = studentId,
            TodaysClass = todaysClass != null ? new ClassroomVM
            {
                ClassroomId = todaysClass.ClassroomId,
                GradeCode = todaysClass.GradeCode,
                SubjectId = todaysClass.SubjectId,
                SubjectName = todaysClass.Subject.Name,
                TeacherId = todaysClass.TeacherId,
                TeacherName = todaysClass.Teacher.Name,
                Schedule = todaysClass.Schedule
            } : null,

            TodaysAttendance = todaysAttendance != null ? new AttendanceRecordVM
            {
                Id = todaysAttendance.Id,
                Date = todaysAttendance.Date,
                Status = todaysAttendance.Status,
                Reason = todaysAttendance.Reason,
                ClassroomId = todaysAttendance.ClassroomId,
                SubjectName = todaysAttendance.Classroom.Subject.Name
            } : null,

            AttendanceHistory = attendanceHistory.Select(ar => new AttendanceRecordVM
            {
                Id = ar.Id,
                Date = ar.Date,
                Status = ar.Status,
                Reason = ar.Reason,
                ClassroomId = ar.ClassroomId,
                SubjectName = ar.Classroom.Subject.Name
            }).ToList()
        };

        return View(attendanceVM);
    }

    [HttpGet]
    public IActionResult MarkAttendance(int? classroomId)
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
        }

        if (!classroomId.HasValue)
        {
            var today = DateTime.Today;
            var todaysClass = db.Classrooms
                .Include(c => c.Teacher)
                .Include(c => c.Subject)
                .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == studentId) 
                         && c.Schedule.Date == today
                         && c.status == "Active")
                .OrderBy(c => c.Schedule)
                .FirstOrDefault();
                
            if (todaysClass == null)
            {
                TempData["Info"] = "No classes scheduled for today.";
                return RedirectToAction("ViewAttendance");
            }
            
            classroomId = todaysClass.ClassroomId;
        }
        
        var classroom = db.Classrooms
            .Include(c => c.Teacher)
            .Include(c => c.Subject)
            .FirstOrDefault(c => c.ClassroomId == classroomId.Value);
            
        if (classroom == null)
        {
            TempData["Error"] = "Class not found.";
            return RedirectToAction("ViewAttendance");
        }
        
        var isEnrolled = db.ClassroomStudents.Any(cs => 
            cs.StudentId == studentId && cs.ClassroomId == classroomId.Value);
            
        if (!isEnrolled)
        {
            TempData["Error"] = "You are not enrolled in this class.";
            return RedirectToAction("ViewAttendance");
        }
        
        var today = DateTime.Today;
        var existingRecord = db.AttendanceRecords
            .FirstOrDefault(ar => ar.StudentId == studentId &&
                              ar.ClassroomId == classroomId.Value &&
                              ar.Date.Date == today);
                              
        if (existingRecord != null)
        {
            TempData["Info"] = $"Attendance already marked as {existingRecord.Status}";
            return RedirectToAction("ViewAttendance");
        }
        
        var classroomVM = new ClassroomVM
        {
            ClassroomId = classroom.ClassroomId,
            GradeCode = classroom.GradeCode,
            SubjectId = classroom.SubjectId,
            SubjectName = classroom.Subject.Name,
            TeacherId = classroom.TeacherId,
            TeacherName = classroom.Teacher.Name,
            Schedule = classroom.Schedule
        };
        
        return View(classroomVM);
    }
    
    [HttpPost]
    public IActionResult MarkAttendance(int classroomId, string status, string reason = null)
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
        }

        var today = DateTime.Today;
        var existingRecord = db.AttendanceRecords
            .FirstOrDefault(ar => ar.StudentId == studentId &&
                                ar.ClassroomId == classroomId &&
                                ar.Date.Date == today);

        if (existingRecord != null)
        {
            existingRecord.Status = status;
            existingRecord.Reason = reason;
        }
        else
        {
            var newRecord = new AttendanceRecord
            {
                StudentId = studentId,
                ClassroomId = classroomId,
                Date = DateTime.Now,
                Status = status,
                Reason = reason
            };
            db.AttendanceRecords.Add(newRecord);
        }

        db.SaveChanges();
        TempData["Success"] = "Attendance recorded successfully!";
        return RedirectToAction("ViewAttendance");
    }
}
