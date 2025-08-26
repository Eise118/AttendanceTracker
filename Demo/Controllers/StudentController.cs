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
        
        // Get today's classes - updated for ClassSchedule
        var today = DateTime.Today;
        var dayOfWeek = today.DayOfWeek;
        var currentTime = DateTime.Now.TimeOfDay;
        
        var classes = db.Classrooms
            .Include(c => c.ClassSessions)
            .Where(c => c.Students.Any(cs => cs.StudentId == studentId) 
                     && c.ClassSessions.Any(s => s.ClassSchedule.DayOfWeek == dayOfWeek)
                     && c.Status == "Active")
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
            .Include(c => c.ClassSessions)
                .ThenInclude(cs => cs.Subject)
            .Include(c => c.ClassSessions)
                .ThenInclude(cs => cs.Teacher)
            .Include(c => c.Students)
                .ThenInclude(cs => cs.Student)
            .Where(c => c.Students.Any(cs => cs.StudentId == studentId) 
                    && c.Status == "Active")
            .Select(c => new ClassroomVM
            {
                ClassroomId = c.Id,
                GradeCode = c.GradeCode,
                SubjectId = c.ClassSessions.Any() ? c.ClassSessions.First().SubjectId : 0,
                SubjectName = c.ClassSessions.Any() ? c.ClassSessions.First().Subject.Name : "Not Assigned",
                TeacherId = c.ClassSessions.Any() ? c.ClassSessions.First().TeacherId : "Not Assigned",
                TeacherName = c.ClassSessions.Any() ? c.ClassSessions.First().Teacher.Name : "Not Assigned",
                // Use the first schedule time as the primary class time
                ClassTime = c.ClassSessions.Any() 
                    ? DateTime.Today.Add(c.ClassSessions.First().ClassSchedule.StartTime)
                    : DateTime.Today,
                DayOfWeek = c.ClassSessions.Any() 
                    ? c.ClassSessions.First().ClassSchedule.DayOfWeek.ToString() 
                    : "Not Scheduled",
                Status = c.Status,
                Schedules = c.ClassSessions.Select(s => new ClassScheduleVM
                {
                    Id = s.Id,
                    DayOfWeek = s.ClassSchedule.DayOfWeek,
                    StartTime = s.ClassSchedule.StartTime,
                    EndTime = s.ClassSchedule.EndTime
                }).ToList()
            })
            .ToList();

        return View(classroomVMs);
    }

//    public IActionResult ViewAttendance()
//    {
//        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
//        if (string.IsNullOrEmpty(studentId))
//        {
//            return RedirectToAction("Login", "Account");
//        }

//        var today = DateTime.Today;
//        var dayOfWeek = today.DayOfWeek;
        
//        // Find today's class based on the day of week
//        var todaysClass = db.Classrooms
//            .Include(c => c.Teacher)
//            .Include(c => c.Subject)
//            .Include(c => c.ClassSchedules)
//            .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == studentId) 
//                     && c.ClassSchedules.Any(s => s.DayOfWeek == dayOfWeek)
//                     && c.Status == "Active")
//            .FirstOrDefault();

//        var attendanceHistory = db.AttendanceRecords
//            .Include(ar => ar.Classroom)
//            .ThenInclude(c => c.Subject)
//            .Where(ar => ar.StudentId == studentId)
//            .OrderByDescending(ar => ar.Date)
//            .Take(10)
//            .ToList();

//        var todaysAttendance = attendanceHistory
//            .FirstOrDefault(ar => ar.Date.Date == today &&
//                              (todaysClass != null && ar.ClassroomId == todaysClass.ClassroomId));

//        var attendanceVM = new AttendanceVM
//        {
//            StudentId = studentId,
//            TodaysClass = todaysClass != null ? new ClassroomVM
//            {
//                ClassroomId = todaysClass.ClassroomId,
//                GradeCode = todaysClass.GradeCode,
//                SubjectId = todaysClass.SubjectId,
//                SubjectName = todaysClass.Subject.Name,
//                TeacherId = todaysClass.TeacherId,
//                TeacherName = todaysClass.Teacher.Name,
//                ClassTime = todaysClass.ClassSchedules.Any() 
//                    ? DateTime.Today.Add(todaysClass.ClassSchedules.First().StartTime)
//                    : DateTime.Today,
//                DayOfWeek = todaysClass.ClassSchedules.Any() 
//                    ? todaysClass.ClassSchedules.First().DayOfWeek.ToString() 
//                    : "Not Scheduled",
//                Schedules = todaysClass.ClassSchedules.Select(s => new ClassScheduleVM
//                {
//                    Id = s.Id,
//                    DayOfWeek = s.DayOfWeek,
//                    StartTime = s.StartTime,
//                }).ToList()
//            } : null,

//            TodaysAttendance = todaysAttendance != null ? new AttendanceRecordVM
//            {
//                Id = todaysAttendance.Id,
//                Date = todaysAttendance.Date,
//                Status = todaysAttendance.Status,
//                Reason = todaysAttendance.Reason,
//                ClassroomId = todaysAttendance.ClassroomId,
//                SubjectName = todaysAttendance.Classroom.Subject.Name
//            } : null,

//            AttendanceHistory = attendanceHistory.Select(ar => new AttendanceRecordVM
//            {
//                Id = ar.Id,
//                Date = ar.Date,
//                Status = ar.Status,
//                Reason = ar.Reason,
//                ClassroomId = ar.ClassroomId,
//                SubjectName = ar.Classroom.Subject.Name
//            }).ToList()
//        };

//        return View(attendanceVM);
//    }

//    [HttpGet]
//    public IActionResult MarkAttendance(int? classroomId)
//    {
//        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
//        if (string.IsNullOrEmpty(studentId))
//        {
//            return RedirectToAction("Login", "Account");
//        }

//        if (!classroomId.HasValue)
//        {
//            var now = DateTime.Today;
//            var todaysClass = db.Classrooms
//                .Include(c => c.Teacher)
//                .Include(c => c.Subject)
//                .Include(c => c.ClassSchedules)
//                .Where(c => c.ClassroomStudents.Any(cs => cs.StudentId == studentId) 
//                         && c.ClassSchedules.Any(s => s.DayOfWeek == now.DayOfWeek)
//                         && c.Status == "Active")
//                .OrderBy(c => c.ClassSchedules.FirstOrDefault().StartTime)
//                .FirstOrDefault();
                
//            if (todaysClass == null)
//            {
//                TempData["Info"] = "No classes scheduled for today.";
//                return RedirectToAction("ViewAttendance");
//            }
            
//            classroomId = todaysClass.ClassroomId;
//        }
        
//        var classroom = db.Classrooms
//            .Include(c => c.Teacher)
//            .Include(c => c.Subject)
//            .FirstOrDefault(c => c.ClassroomId == classroomId.Value);
            
//        if (classroom == null)
//        {
//            TempData["Error"] = "Class not found.";
//            return RedirectToAction("ViewAttendance");
//        }
        
//        var isEnrolled = db.ClassroomStudents.Any(cs => 
//            cs.StudentId == studentId && cs.ClassroomId == classroomId.Value);
            
//        if (!isEnrolled)
//        {
//            TempData["Error"] = "You are not enrolled in this class.";
//            return RedirectToAction("ViewAttendance");
//        }
        
//        var today = DateTime.Today;
//        var existingRecord = db.AttendanceRecords
//            .FirstOrDefault(ar => ar.StudentId == studentId &&
//                              ar.ClassroomId == classroomId.Value &&
//                              ar.Date.Date == today);
                              
//        if (existingRecord != null)
//        {
//            TempData["Info"] = $"Attendance already marked as {existingRecord.Status}";
//            return RedirectToAction("ViewAttendance");
//        }
        
//        var classroomVM = new ClassroomVM
//        {
//            ClassroomId = classroom.ClassroomId,
//            GradeCode = classroom.GradeCode,
//            SubjectId = classroom.SubjectId,
//            SubjectName = classroom.Subject.Name,
//            TeacherId = classroom.TeacherId,
//            TeacherName = classroom.Teacher.Name,
//            ClassTime = classroom.ClassSchedules.Any() 
//                ? DateTime.Today.Add(classroom.ClassSchedules.First().StartTime)
//                : DateTime.Today
//};
        
//        return View(classroomVM);
//    }
    
//    [HttpPost]
//    public IActionResult MarkAttendance(int classroomId, string status, string reason = null)
//    {
//        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
//        if (string.IsNullOrEmpty(studentId))
//        {
//            return RedirectToAction("Login", "Account");
//        }

//        var today = DateTime.Today;
//        var existingRecord = db.AttendanceRecords
//            .FirstOrDefault(ar => ar.StudentId == studentId &&
//                                ar.ClassroomId == classroomId &&
//                                ar.Date.Date == today);

//        if (existingRecord != null)
//        {
//            existingRecord.Status = status;
//            existingRecord.Reason = reason;
//        }
//        else
//        {
//            var newRecord = new AttendanceRecord
//            {
//                StudentId = studentId,
//                ClassroomId = classroomId,
//                Date = DateTime.Now,
//                Status = status,
//                Reason = reason
//            };
//            db.AttendanceRecords.Add(newRecord);
//        }

//        db.SaveChanges();
//        TempData["Success"] = "Attendance recorded successfully!";
//        return RedirectToAction("ViewAttendance");
//    }
}
