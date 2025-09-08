using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Demo.Models;
using Demo.Services; // Add this using directive
using System.Security.Claims;

namespace Demo.Controllers;

[Authorize(Roles = "Student")]
public class StudentController : Controller
{
    private readonly DB db;
    private readonly AttendanceCodeService _attendanceCodeService;

    public StudentController(DB db, AttendanceCodeService attendanceCodeService)
    {
        this.db = db;
        _attendanceCodeService = attendanceCodeService;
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

    public IActionResult MarkAttendance()
    {
        return View(new MarkAttendanceVM());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MarkAttendance(MarkAttendanceVM model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
        }

        // Check if code exists and is valid
        if (!_attendanceCodeService.TryValidateCode(model.AttendanceCode, out var sessionInfo) ||
            sessionInfo.Expiration <= DateTime.Now)
        {
            ModelState.AddModelError("AttendanceCode", "Invalid or expired attendance code.");
            return View(model);
        }

        int sessionId = sessionInfo.SessionId;

        // Get the class session
        var session = db.ClassSessions
            .Include(cs => cs.Classroom)
            .FirstOrDefault(cs => cs.Id == sessionId);

        if (session == null)
        {
            ModelState.AddModelError("", "The class session was not found.");
            return View(model);
        }

        // Check if student is enrolled in this class
        bool isEnrolled = db.ClassroomStudents
            .Any(cs => cs.StudentId == studentId && cs.ClassroomId == session.ClassroomId);

        if (!isEnrolled)
        {
            ModelState.AddModelError("", "You are not enrolled in this class.");
            return View(model);
        }

        // Check if attendance already exists
        var existingAttendance = db.AttendanceRecords
            .FirstOrDefault(ar => ar.ClassSessionId == sessionId && ar.StudentId == studentId);

        if (existingAttendance != null)
        {
            // Update existing record
            existingAttendance.Status = "Present";
            existingAttendance.Date = DateTime.Now;
        }
        else
        {
            // Create new record
            db.AttendanceRecords.Add(new AttendanceRecord
            {
                ClassSessionId = sessionId,
                StudentId = studentId,
                Status = "Present",
                Date = DateTime.Now
            });
        }

        db.SaveChanges();

        TempData["Success"] = "Your attendance has been marked successfully!";
        return RedirectToAction("ViewAttendance");
    }

    public IActionResult ViewAttendance()
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
        }

        // Get all classrooms the student is enrolled in
        var classrooms = db.ClassroomStudents
            .Where(cs => cs.StudentId == studentId)
            .Select(cs => cs.Classroom)
            .Where(c => c.Status == "Active")
            .ToList();

        var attendanceSummaries = new List<ClassAttendanceSummaryVM>();

        foreach (var classroom in classrooms)
        {
            // Get all class sessions for this classroom
            var sessions = db.ClassSessions
                .Include(cs => cs.Subject)
                .Where(cs => cs.ClassroomId == classroom.Id && !cs.IsCancelled)
                .ToList();

            if (!sessions.Any())
                continue;

            // Get attendance records for this student in these sessions
            var attendanceRecords = db.AttendanceRecords
                .Where(ar => ar.StudentId == studentId &&
                      sessions.Select(s => s.Id).Contains(ar.ClassSessionId))
                .ToList();

            int totalSessions = sessions.Count;
            int presentCount = attendanceRecords.Count(ar => ar.Status == "Present");
            int lateCount = attendanceRecords.Count(ar => ar.Status == "Late");
            int absentCount = totalSessions - (presentCount + lateCount);

            // Calculate attendance percentage (present + late count as attended)
            double attendancePercentage = totalSessions > 0
                ? Math.Round(((double)(presentCount + lateCount) / totalSessions) * 100, 1)
                : 0;

            var subjectName = sessions.First().Subject.Name;

            attendanceSummaries.Add(new ClassAttendanceSummaryVM
            {
                ClassroomId = classroom.Id,
                GradeCode = classroom.GradeCode,
                SubjectName = subjectName,
                TotalSessions = totalSessions,
                PresentCount = presentCount,
                LateCount = lateCount,
                AbsentCount = absentCount,
                AttendancePercentage = attendancePercentage
            });
        }

        // Get detailed attendance records for all classes
        var detailedAttendance = db.AttendanceRecords
            .Include(ar => ar.ClassSession)
                .ThenInclude(cs => cs.Subject)
            .Include(ar => ar.ClassSession)
                .ThenInclude(cs => cs.Classroom)
            .Where(ar => ar.StudentId == studentId)
            .OrderByDescending(ar => ar.Date)
            .Select(ar => new AttendanceRecordDetailVM
            {
                Id = ar.Id,
                Date = ar.Date,
                Status = ar.Status,
                Reason = ar.Reason,
                ClassroomId = ar.ClassSession.ClassroomId,
                SubjectName = ar.ClassSession.Subject.Name,
                GradeCode = ar.ClassSession.Classroom.GradeCode
            })
            .ToList();

        var viewModel = new StudentAttendanceOverviewVM
        {
            ClassAttendanceSummaries = attendanceSummaries,
            DetailedAttendanceRecords = detailedAttendance
        };

        return View(viewModel);
    }
}