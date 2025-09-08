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
            .Include(c => c.ClassSessions)
                .ThenInclude(cs => cs.ClassSchedule) // Make sure to include ClassSchedule
            .Include(c => c.Students)
                .ThenInclude(cs => cs.Student)
            .Where(c => c.Students.Any(cs => cs.StudentId == studentId)
                    && c.Status == "Active")
            .Select(c => new ClassroomVM
            {
                ClassroomId = c.Id,
                GradeCode = c.GradeCode,
                Status = c.Status,
                
                // Get representative class info from the first session (if any)
                SubjectId = c.ClassSessions.Any() ? c.ClassSessions.First().SubjectId : 0,
                SubjectName = c.ClassSessions.Any() ? c.ClassSessions.First().Subject.Name : "Not Assigned",
                TeacherId = c.ClassSessions.Any() ? c.ClassSessions.First().TeacherId : "Not Assigned",
                TeacherName = c.ClassSessions.Any() ? c.ClassSessions.First().Teacher.Name : "Not Assigned",
                ClassTime = c.ClassSessions.Any()
                    ? DateTime.Today.Add(c.ClassSessions.First().ClassSchedule.StartTime)
                    : DateTime.Today,
                DayOfWeek = c.ClassSessions.Any()
                    ? c.ClassSessions.First().ClassSchedule.DayOfWeek.ToString()
                    : "Not Scheduled",
                    
                // Get SCHEDULES instead of SESSIONS by joining with ClassSchedule
                Schedules = db.ClassSchedules
                    .Where(cs => cs.ClassroomId == c.Id && cs.Status == "Active")
                    .Select(s => new ClassScheduleVM
                    {
                        Id = s.Id,
                        DayOfWeek = s.DayOfWeek,
                        StartTime = s.StartTime,
                        EndTime = s.EndTime,
                        SubjectName = s.Subject.Name,
                        TeacherName = s.Teacher.Name,
                        ClassroomGradeCode = c.GradeCode,
                        Status = s.Status,
                        TermName = s.Term.Name
                    })
                    .ToList()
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

    // GET: Student/GetTimetableForWeek
    [HttpGet]
    public IActionResult GetTimetableForWeek(string studentId, string weekStartDate)
    {
        try
        {
            // Parse the week start date from the query parameter
            if (!DateTime.TryParse(weekStartDate, out DateTime startDate))
            {
                // Default to current week's Sunday if invalid date
                startDate = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
            }

            // Calculate week end date (Saturday)
            DateTime endDate = startDate.AddDays(6);

            // Set the week start date for the view to use
            ViewBag.CurrentDisplayDate = startDate;

            // Convert to DateOnly for database comparison
            DateOnly weekStartDateOnly = DateOnly.FromDateTime(startDate);
            DateOnly weekEndDateOnly = DateOnly.FromDateTime(endDate);

            // Get currently logged-in student ID if not provided
            if (string.IsNullOrEmpty(studentId))
            {
                studentId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(studentId))
                {
                    return PartialView("_ErrorPartial", "Student ID not found");
                }
            }

            // Get all classrooms the student is enrolled in
            var classrooms = db.ClassroomStudents
                .Where(cs => cs.StudentId == studentId)
                .Select(cs => cs.ClassroomId)
                .ToList();

            if (!classrooms.Any())
            {
                return PartialView("_ErrorPartial", "You are not enrolled in any classes");
            }

            var scheduleVMs = new List<ClassScheduleVM>();

            // 1. First, get all active sessions specifically scheduled for this week for the student's classrooms
            var weeklySessions = db.ClassSessions
                .Where(cs => classrooms.Contains(cs.ClassroomId) &&
                           cs.SessionDate >= weekStartDateOnly &&
                           cs.SessionDate <= weekEndDateOnly &&
                           !cs.IsCancelled)
                .Include(cs => cs.ClassSchedule)
                    .ThenInclude(cs => cs.Term)
                .Include(cs => cs.Subject)
                .Include(cs => cs.Teacher)
                .Include(cs => cs.Classroom)
                .ToList();

            // 2. Add sessions to view models, checking for nulls to avoid errors
            foreach (var session in weeklySessions)
            {
                if (session.ClassSchedule != null &&
                    session.Subject != null &&
                    session.Teacher != null)
                {
                    // Get day of week from session date
                    var dayOfWeek = session.SessionDate.DayOfWeek;

                    // Check if this is a special session or if it differs from its schedule
                    bool isSpecial = session.ClassSchedule.Status == "Special" ||
                                     session.TeacherId != session.ClassSchedule.TeacherId ||
                                     session.SubjectId != session.ClassSchedule.SubjectId;

                    scheduleVMs.Add(new ClassScheduleVM
                    {
                        Id = session.Id,
                        DayOfWeek = dayOfWeek,
                        StartTime = session.ClassSchedule.StartTime,
                        EndTime = session.ClassSchedule.EndTime,
                        SubjectName = session.Subject.Name ?? "Unknown Subject",
                        TeacherName = session.Teacher.Name ?? "Unknown Teacher",
                        TermName = session.ClassSchedule.Term?.Name ?? "Unknown Term",
                        ClassroomGradeCode = session.Classroom?.GradeCode ?? "Unknown Grade",
                        Status = isSpecial ? "SpecialSession" : "Active"
                    });
                }
            }

            // 3. Get regular schedules that are active and apply to this week's date range
            var regularSchedules = db.ClassSchedules
                .Where(cs => classrooms.Contains(cs.ClassroomId) &&
                           cs.Status == "Active" &&
                           cs.Term.StartDate <= weekEndDateOnly &&
                           cs.Term.EndDate >= weekStartDateOnly)
                .Include(cs => cs.Subject)
                .Include(cs => cs.Teacher)
                .Include(cs => cs.Classroom)
                .Include(cs => cs.Term)
                .ToList();

            // 4. For each regular schedule, find the corresponding day in the current week
            foreach (var schedule in regularSchedules)
            {
                // Find the date in this week that matches the schedule's day of week
                var sessionDate = startDate;
                while (sessionDate.DayOfWeek != schedule.DayOfWeek && sessionDate <= endDate)
                {
                    sessionDate = sessionDate.AddDays(1);
                }

                // Skip if no matching day in this week
                if (sessionDate > endDate)
                    continue;

                // Convert to DateOnly for comparison
                var sessionDateOnly = DateOnly.FromDateTime(sessionDate);

                // Check if this date falls within the term date range (extra validation)
                if (sessionDateOnly < schedule.Term.StartDate || sessionDateOnly > schedule.Term.EndDate)
                    continue;

                // Check if there's already an existing session (cancelled or not) for this date and schedule
                var existingSession = db.ClassSessions.FirstOrDefault(ws =>
                    ws.SessionDate == sessionDateOnly &&
                    ws.ClassScheduleId == schedule.Id);

                // If there's an existing session and it's not cancelled, we've already included it above
                // If there's an existing session but it's cancelled, we skip it
                if (existingSession != null)
                {
                    // If cancelled, we don't show it (as we're only showing active sessions)
                    if (existingSession.IsCancelled)
                        continue;

                    // If not cancelled, it would have been included in weeklySessions already
                    continue;
                }

                // If there's no existing session record for this schedule on this date,
                // add the regular schedule to show what would normally happen
                if (schedule.Subject != null && schedule.Teacher != null)
                {
                    scheduleVMs.Add(new ClassScheduleVM
                    {
                        Id = schedule.Id,
                        DayOfWeek = schedule.DayOfWeek,
                        StartTime = schedule.StartTime,
                        EndTime = schedule.EndTime,
                        SubjectName = schedule.Subject.Name ?? "Unknown Subject",
                        TeacherName = schedule.Teacher.Name ?? "Unknown Teacher",
                        TermName = schedule.Term?.Name ?? "Unknown Term",
                        ClassroomGradeCode = schedule.Classroom?.GradeCode ?? "Unknown Grade",
                        Status = "Scheduled" // Indicate this is from the schedule, not an actual session yet
                    });
                }
            }

            // Sort the schedules by day of week and then by start time
            scheduleVMs = scheduleVMs
                .OrderBy(s => (int)s.DayOfWeek)
                .ThenBy(s => s.StartTime)
                .ToList();

            return PartialView("_TimeTablePartial", scheduleVMs);
        }
        catch (Exception ex)
        {
            // Log the full exception details
            Console.WriteLine($"Error in GetTimetableForWeek: {ex}");

            // Return a user-friendly error message
            return PartialView("_ErrorPartial", $"Error loading timetable: {ex.Message}");
        }
    }
}