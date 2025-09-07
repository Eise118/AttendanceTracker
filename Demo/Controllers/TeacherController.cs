using Demo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;
using X.PagedList;
using X.PagedList.Extensions;

namespace Demo.Controllers;


[Authorize(Roles = "Teacher")]
public class TeacherController : Controller
{
    private readonly DB db;
    private readonly Helper hp;

    // this dictionary will store temporary attendance codes for sessions in memory
    private static Dictionary<int, (string Code, DateTime Expiration)> _attendanceCodes = new();

    public TeacherController(DB db, Helper hp)
    {
        this.db = db;
        this.hp = hp;
    }

    public IActionResult Index()
    {
        return View();
    }

    // GET: Teacher/ViewSchedule
    public IActionResult ViewSchedule()
    {
        try
        {
            var teacherId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(teacherId))
            {
                return RedirectToAction("Login", "Account");
            }

            // Get current teacher info for display
            var teacher = db.Teachers.FirstOrDefault(t => t.Id == teacherId);
            if (teacher == null)
            {
                return NotFound("Teacher not found");
            }

            ViewBag.TeacherId = teacherId;
            ViewBag.TeacherName = teacher.Name;

            // Get current week date range
            var today = DateTime.Today;
            var weekStart = today.AddDays(-(int)today.DayOfWeek); // Get Sunday
            var weekEnd = weekStart.AddDays(6); // Get Saturday

            // Convert to DateOnly for database comparison
            DateOnly weekStartDateOnly = DateOnly.FromDateTime(weekStart);
            DateOnly weekEndDateOnly = DateOnly.FromDateTime(weekEnd);

            // Use the helper method to get initial schedules
            var schedules = GetTeacherSchedulesForWeek(teacherId, weekStartDateOnly, weekEndDateOnly);

            // Set the current display date for the timetable partial
            ViewBag.CurrentDisplayDate = weekStart;

            return View(schedules);
        }
        catch (Exception ex)
        {
            // Log the error
            return View(new List<ClassScheduleVM>());
        }
    }

    // GET: Teacher/GetTimetableForWeek
    [HttpGet]
    public IActionResult GetTimetableForWeek(string teacherId, string weekStartDate)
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

            var scheduleVMs = new List<ClassScheduleVM>();

            // Get currently logged-in teacher ID if not provided
            if (string.IsNullOrEmpty(teacherId))
            {
                teacherId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(teacherId))
                {
                    return PartialView("_ErrorPartial", "Teacher ID not found");
                }
            }

            // 1. First, get all active sessions specifically scheduled for this teacher this week
            var weeklySessions = db.ClassSessions
                .Where(cs => cs.TeacherId == teacherId &&
                           cs.SessionDate >= weekStartDateOnly &&
                           cs.SessionDate <= weekEndDateOnly &&
                           !cs.IsCancelled)
                .Include(cs => cs.ClassSchedule)
                    .ThenInclude(cs => cs.Term)
                .Include(cs => cs.Subject)
                .Include(cs => cs.Teacher)
                .Include(cs => cs.Classroom)
                .ToList();

            // 2. Add sessions to view models
            foreach (var session in weeklySessions)
            {
                if (session.ClassSchedule != null && session.Subject != null)
                {
                    // Get day of week from session date
                    var dayOfWeek = session.SessionDate.DayOfWeek;

                    // Check if this is a special session
                    bool isSpecial = session.ClassSchedule.Status == "Special";

                    scheduleVMs.Add(new ClassScheduleVM
                    {
                        Id = session.Id,
                        DayOfWeek = dayOfWeek,
                        StartTime = session.ClassSchedule.StartTime,
                        EndTime = session.ClassSchedule.EndTime,
                        SubjectName = session.Subject.Name ?? "Unknown Subject",
                        TeacherName = session.Teacher?.Name ?? "Unknown Teacher",
                        TermName = session.ClassSchedule.Term?.Name ?? "Unknown Term",
                        ClassroomGradeCode = session.Classroom?.GradeCode ?? "Unknown Grade",
                        Status = isSpecial ? "SpecialSession" : "Active"
                    });
                }
            }

            // 3. Get regular schedules for this teacher that are active and apply to this week's date range
            var regularSchedules = db.ClassSchedules
                .Where(cs => cs.TeacherId == teacherId &&
                           cs.Status == "Active" &&
                           cs.Term.StartDate <= weekEndDateOnly &&
                           cs.Term.EndDate >= weekStartDateOnly)
                .Include(cs => cs.Subject)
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

                // Check if this date falls within the term date range
                if (sessionDateOnly < schedule.Term.StartDate || sessionDateOnly > schedule.Term.EndDate)
                    continue;

                // Check if there's already an existing session for this date and schedule
                var existingSession = db.ClassSessions.FirstOrDefault(ws =>
                    ws.SessionDate == sessionDateOnly &&
                    ws.ClassScheduleId == schedule.Id);

                // If there's an existing session and it's not cancelled, we've already included it
                // If there's an existing session but it's cancelled, we skip it
                if (existingSession != null)
                {
                    if (existingSession.IsCancelled)
                        continue;
                    continue; // Already included in weeklySessions
                }

                // If there's no existing session record for this schedule on this date,
                // add the regular schedule to show what would normally happen
                if (schedule.Subject != null)
                {
                    scheduleVMs.Add(new ClassScheduleVM
                    {
                        Id = schedule.Id,
                        DayOfWeek = schedule.DayOfWeek,
                        StartTime = schedule.StartTime,
                        EndTime = schedule.EndTime,
                        SubjectName = schedule.Subject.Name ?? "Unknown Subject",
                        TeacherName = "You", // This is the teacher's own schedule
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
            // Return a user-friendly error message
            return PartialView("_ErrorPartial", $"Error loading timetable: {ex.Message}");
        }
    }

    // GET: Teacher/GetScheduleDetails
    public IActionResult GetScheduleDetails(string teacherId, string weekStartDate)
    {
        try
        {
            if (string.IsNullOrEmpty(teacherId))
            {
                return BadRequest("Teacher ID is required");
            }

            DateOnly startDate;
            if (!DateOnly.TryParse(weekStartDate, out startDate))
            {
                startDate = DateOnly.FromDateTime(DateTime.Today);
            }

            var endDate = startDate.AddDays(6);

            // Get the schedules for this teacher for the specified week
            var schedules = GetTeacherSchedulesForWeek(teacherId, startDate, endDate);

            // Return HTML partial with schedules
            var html = "";

            if (!schedules.Any())
            {
                html += "<tr><td colspan='4' class='text-center'>No schedules found for this week.</td></tr>";
                return Content(html, "text/html");
            }

            foreach (var schedule in schedules.OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime))
            {
                html += $@"<tr>
                        <td>{schedule.DayOfWeek}</td>
                        <td>{schedule.StartTime:hh\:mm} - {schedule.EndTime:hh\:mm}</td>
                        <td>{schedule.SubjectName}</td>
                        <td>{schedule.ClassroomGradeCode}</td>
                      </tr>";
            }

            return Content(html, "text/html");
        }
        catch (Exception ex)
        {
            return Content($"<tr><td colspan='4' class='text-danger'>Error loading schedule: {ex.Message}</td></tr>", "text/html");
        }
    }

    // Helper method to get teacher schedules for a specific week
    private List<ClassScheduleVM> GetTeacherSchedulesForWeek(string teacherId, DateOnly weekStartDate, DateOnly weekEndDate)
    {
        var scheduleVMs = new List<ClassScheduleVM>();

        // Get both active sessions and regular schedules
        var sessions = db.ClassSessions
            .Where(cs => cs.TeacherId == teacherId &&
                      cs.SessionDate >= weekStartDate &&
                      cs.SessionDate <= weekEndDate &&
                      !cs.IsCancelled)
            .Include(cs => cs.ClassSchedule)
            .Include(cs => cs.Subject)
            .Include(cs => cs.Classroom)
            .ToList();

        foreach (var session in sessions)
        {
            if (session.ClassSchedule != null && session.Subject != null)
            {
                scheduleVMs.Add(new ClassScheduleVM
                {
                    Id = session.Id,
                    DayOfWeek = session.SessionDate.DayOfWeek,
                    StartTime = session.ClassSchedule.StartTime,
                    EndTime = session.ClassSchedule.EndTime,
                    SubjectName = session.Subject.Name,
                    ClassroomGradeCode = session.Classroom?.GradeCode,
                    TermName = session.ClassSchedule.Term?.Name,
                    Status = session.ClassSchedule.Status == "Special" ? "SpecialSession" : "Active"
                });
            }
        }

        // Get regular schedules without existing sessions
        var regularSchedules = db.ClassSchedules
            .Where(cs => cs.TeacherId == teacherId &&
                       cs.Status == "Active" &&
                       cs.Term.StartDate <= weekEndDate &&
                       cs.Term.EndDate >= weekStartDate)
            .Include(cs => cs.Subject)
            .Include(cs => cs.Classroom)
            .Include(cs => cs.Term)
            .ToList();

        foreach (var schedule in regularSchedules)
        {
            // Find the date in this week that matches the schedule's day of week
            DateTime weekDate = weekStartDate.ToDateTime(TimeOnly.MinValue);
            DateTime endDateTime = weekEndDate.ToDateTime(TimeOnly.MinValue);

            while (weekDate <= endDateTime)
            {
                if (weekDate.DayOfWeek == schedule.DayOfWeek)
                {
                    DateOnly sessionDateOnly = DateOnly.FromDateTime(weekDate);

                    // Check if within term dates
                    if (sessionDateOnly >= schedule.Term.StartDate && sessionDateOnly <= schedule.Term.EndDate)
                    {
                        // Check if there's already a session for this
                        var existingSession = db.ClassSessions.FirstOrDefault(ws =>
                            ws.SessionDate == sessionDateOnly &&
                            ws.ClassScheduleId == schedule.Id);

                        // Only add if no session exists or it's cancelled
                        if (existingSession == null || existingSession.IsCancelled)
                        {
                            scheduleVMs.Add(new ClassScheduleVM
                            {
                                Id = schedule.Id,
                                DayOfWeek = schedule.DayOfWeek,
                                StartTime = schedule.StartTime,
                                EndTime = schedule.EndTime,
                                SubjectName = schedule.Subject?.Name,
                                ClassroomGradeCode = schedule.Classroom?.GradeCode,
                                TermName = schedule.Term?.Name,
                                Status = "Scheduled"
                            });
                        }
                    }
                    break; // Found the day in this week
                }
                weekDate = weekDate.AddDays(1);
            }
        }

        // Sort by day and time
        return scheduleVMs.OrderBy(s => (int)s.DayOfWeek).ThenBy(s => s.StartTime).ToList();
    }

    public IActionResult ManageClasses()
    {
        // Implement as needed for future functionality
        return View();
    }

    public IActionResult UpcomingClasses(int? page)
    {
        // Default to page 1 if no page is specified
        int pageNumber = page ?? 1;
        int pageSize = 6; // Show 6 classes per page

        // Get the current teacher's ID from claims
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(teacherId))
        {
            return RedirectToAction("Login", "Account");
        }

        // Get current and previous sessions for this teacher
        var today = DateOnly.FromDateTime(DateTime.Now);
        var now = DateTime.Now.TimeOfDay;

        // Get all class sessions that have been scheduled for this teacher
        var allSessions = db.ClassSessions
            .Include(cs => cs.ClassSchedule)
            .Include(cs => cs.Classroom)
            .Include(cs => cs.Subject)
            .Where(cs => cs.TeacherId == teacherId)
            .ToList();

        // Check if each session has attendance records with valid status
        var sessionIds = allSessions.Select(s => s.Id).ToList();
        var sessionsWithAttendance = db.AttendanceRecords
            .Where(ar => sessionIds.Contains(ar.ClassSessionId) &&
                   (ar.Status == "Present" || ar.Status == "Late" ||
                    ar.Status == "Absent"))
            .GroupBy(ar => ar.ClassSessionId)
            .Select(g => new { SessionId = g.Key, Count = g.Count() })
            .ToDictionary(x => x.SessionId, x => x.Count);

        // Separate current/upcoming from past sessions
        var allUpcomingAndCurrentSessions = allSessions
            .Where(s => s.SessionDate >= today && !s.IsCancelled)
            .Select(s => {
                return new ClassSessionDetailVM
                {
                    SessionId = s.Id,
                    ClassroomId = s.ClassroomId,
                    GradeCode = s.Classroom.GradeCode,
                    SessionDate = s.SessionDate,
                    StartTime = s.ClassSchedule.StartTime,
                    EndTime = s.ClassSchedule.EndTime,
                    SubjectName = s.Subject.Name,
                    SubjectId = s.SubjectId,
                    IsCancelled = s.IsCancelled,
                    CancellationReason = s.CancellationReason,
                    HasAttendanceRecords = sessionsWithAttendance.ContainsKey(s.Id) && sessionsWithAttendance[s.Id] > 0
                };
            })
            .OrderBy(s => s.SessionDate)
            .ThenBy(s => s.StartTime)
            .ToList();

        // Create a paged list from the SESSIONS, not the view model
        var pagedSessions = allUpcomingAndCurrentSessions.ToPagedList(pageNumber, pageSize);

        // Create the view model with only the paged sessions
        var viewModel = new TeacherClassSessionsVM
        {
            UpcomingAndCurrentSessions = pagedSessions.ToList(),
            CurrentDateTime = DateTime.Now
        };

        // Set ViewBag for pagination information
        ViewBag.TotalSessions = allUpcomingAndCurrentSessions.Count;
        ViewBag.TotalPages = (int)Math.Ceiling(allUpcomingAndCurrentSessions.Count / (double)pageSize);
        ViewBag.CurrentPage = pageNumber;

        return View(new StaticPagedList<TeacherClassSessionsVM>(
            new List<TeacherClassSessionsVM> { viewModel },
            pageNumber,
            pageSize,
            (int)Math.Ceiling(allUpcomingAndCurrentSessions.Count / (double)pageSize)
        ));
    }

    // Helper method to determine session status
    private string DetermineSessionStatus(DateOnly sessionDate, TimeSpan startTime, TimeSpan endTime)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var now = DateTime.Now.TimeOfDay;

        if (sessionDate > today)
        {
            return "Upcoming";
        }
        else if (sessionDate == today)
        {
            if (now >= startTime && now <= endTime)
            {
                return "In Progress";
            }
            else if (now < startTime)
            {
                return "Today";
            }
            else // now > endTime
            {
                return "Past";
            }
        }
        else // sessionDate < today
        {
            return "Past";
        }
    }

    // GET: Teacher/SessionAttendance/5
    public IActionResult SessionAttendance(int id)
    {
        // Get the current teacher's ID from claims
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(teacherId))
        {
            return RedirectToAction("Login", "Account");
        }

        // Get the class session with related data
        var session = db.ClassSessions
            .Include(cs => cs.ClassSchedule)
            .Include(cs => cs.Classroom)
            .Include(cs => cs.Subject)
            .FirstOrDefault(cs => cs.Id == id && cs.TeacherId == teacherId);

        if (session == null)
        {
            TempData["Error"] = "Session not found or you don't have access.";
            return RedirectToAction("ManageAttendance");
        }

        // Get all students enrolled in the class
        var students = db.ClassroomStudents
            .Include(cs => cs.Student)
            .Where(cs => cs.ClassroomId == session.ClassroomId && cs.Student.Status == "Active")
            .Select(cs => cs.Student)
            .ToList();

        // Get any existing attendance records for this session
        // Fix: Get all records and group them by student ID to avoid duplicate key errors
        var attendanceRecordsList = db.AttendanceRecords
            .Where(ar => ar.ClassSessionId == id)
            .ToList();
            
        // Create a dictionary with the most recent attendance record for each student
        var attendanceRecords = attendanceRecordsList
            .GroupBy(ar => ar.StudentId)
            .ToDictionary(
                g => g.Key, 
                g => g.OrderByDescending(ar => ar.Date).First() // Take the most recent record
            );

        // Check if session is active
        var sessionDate = session.SessionDate;
        var today = DateOnly.FromDateTime(DateTime.Now);
        var isSessionToday = sessionDate == today;
        var now = DateTime.Now.TimeOfDay;
        var isSessionActive = isSessionToday && now >= session.ClassSchedule.StartTime && now <= session.ClassSchedule.EndTime;

        // Get attendance code if it exists and is still valid
        string code = "";
        DateTime expirationTime = DateTime.MinValue;

        if (_attendanceCodes.TryGetValue(id, out var codeInfo))
        {
            // Check if code is expired
            if (codeInfo.Expiration > DateTime.Now)
            {
                code = codeInfo.Code;
                expirationTime = codeInfo.Expiration;
            }
            else
            {
                // Clean up expired code
                _attendanceCodes.Remove(id);
            }
        }

        // Create the view model
        var studentVMs = students.Select(s => new StudentAttendanceVM
        {
            StudentId = s.Id,
            Name = s.Name,
            AttendanceStatus = attendanceRecords.ContainsKey(s.Id) ? attendanceRecords[s.Id].Status : "Absent",
            TimeRecorded = attendanceRecords.ContainsKey(s.Id) ? attendanceRecords[s.Id].Date : null,
            Remarks = attendanceRecords.ContainsKey(s.Id) ? attendanceRecords[s.Id].Reason : null,
            IsEditable = isSessionActive || isSessionToday // Only allow editing if session is today
        }).ToList();

        var viewModel = new ManageAttendanceVM
        {
            SessionId = session.Id,
            ClassroomId = session.ClassroomId,
            GradeCode = session.Classroom.GradeCode,
            SessionDate = session.SessionDate,
            StartTime = session.ClassSchedule.StartTime,
            EndTime = session.ClassSchedule.EndTime,
            SubjectName = session.Subject.Name,
            Students = studentVMs,
            AttendanceCode = code,
            CodeExpirationTime = expirationTime,
        };

        return View(viewModel);
    }

    // POST: Teacher/UpdateAttendance
    [HttpPost]
    public IActionResult UpdateAttendance(int sessionId, string studentId, string status, string remarks)
    {
        try
        {
            // Validate input
            if (string.IsNullOrEmpty(studentId) || string.IsNullOrEmpty(status))
            {
                return Json(new { success = false, message = "Required fields missing" });
            }

            var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Check if session belongs to this teacher
            var session = db.ClassSessions
                .Include(s => s.Classroom)
                .Include(s => s.Subject)
                .Include(s => s.Teacher)
                .FirstOrDefault(s => s.Id == sessionId && s.TeacherId == teacherId);

            if (session == null)
            {
                return Json(new { success = false, message = "Invalid session" });
            }

            // Check if student exists
            var student = db.Students.FirstOrDefault(s => s.Id == studentId);
            if (student == null)
            {
                return Json(new { success = false, message = "Student not found" });
            }

            // Check for existing record
            var existingRecord = db.AttendanceRecords
                .FirstOrDefault(ar => ar.ClassSessionId == sessionId && ar.StudentId == studentId);

            var previousStatus = existingRecord?.Status;
            var isNowLate = status == "Late";
            var shouldSendEmail = previousStatus != "Late" && isNowLate; // Only send email if status is changed to Late

            if (existingRecord == null)
            {
                // Create new attendance record
                var newRecord = new AttendanceRecord
                {
                    ClassSessionId = sessionId,
                    StudentId = studentId,
                    Status = status,
                    Reason = remarks,
                    Date = DateTime.Now
                };
                db.AttendanceRecords.Add(newRecord);

                if (isNowLate)
                {
                    shouldSendEmail = true;
                }
            }
            else
            {
                // Update existing record
                existingRecord.Status = status;
                existingRecord.Reason = remarks;
                existingRecord.Date = DateTime.Now;
            }

            db.SaveChanges();

            // Send late notification email if needed
            if (shouldSendEmail && !string.IsNullOrEmpty(student.Email))
            {
                try
                {
                    // Send email notification
                    hp.SendLateAttendanceEmail(
                        student.Email,
                        student.Name,
                        session.Classroom.GradeCode,
                        session.Subject.Name,
                        session.SessionDate,
                        session.Teacher.Name
                    );
                }
                catch (Exception ex)
                {
                    // Log the error but don't fail the attendance update
                    Console.WriteLine($"Failed to send late notification email: {ex.Message}");
                }
            }

            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    // POST: Teacher/GenerateAttendanceCode
    [HttpPost]
    public IActionResult GenerateAttendanceCode(int sessionId)
    {
        // Get the current teacher's ID from claims
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(teacherId))
        {
            return Json(new { success = false, message = "Authentication required" });
        }

        // Verify the session belongs to this teacher
        var session = db.ClassSessions
            .Include(cs => cs.ClassSchedule)
            .FirstOrDefault(cs => cs.Id == sessionId && cs.TeacherId == teacherId);

        if (session == null)
        {
            return Json(new { success = false, message = "Session not found or access denied" });
        }

        try
        {
            // Generate a random 6-digit code
            var random = new Random();
            var code = random.Next(100000, 999999).ToString();

            // Determine expiration time - either session end time or 15 minutes, whichever comes first
            var sessionEndTime = new DateTime(
                DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day,
                session.ClassSchedule.EndTime.Hours,
                session.ClassSchedule.EndTime.Minutes,
                session.ClassSchedule.EndTime.Seconds);

            var fifteenMinutesFromNow = DateTime.Now.AddMinutes(15);
            var expirationTime = sessionEndTime < fifteenMinutesFromNow ? sessionEndTime : fifteenMinutesFromNow;

            // Store code in memory
            _attendanceCodes[sessionId] = (code, expirationTime);

            return Json(new
            {
                success = true,
                code = code,
                expirationTime = expirationTime.ToString("yyyy-MM-ddTHH:mm:ss"),
                expirationDisplay = expirationTime.ToString("hh:mm tt")
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    // POST: Teacher/BulkUpdateAttendance
    [HttpPost]
    public IActionResult BulkUpdateAttendance(int sessionId, List<StudentAttendanceVM> students)
    {
        // Get the current teacher's ID from claims
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(teacherId))
        {
            TempData["Error"] = "Authentication required";
            return RedirectToAction("ManageAttendance");
        }

        // Verify the session belongs to this teacher
        var session = db.ClassSessions.FirstOrDefault(cs => cs.Id == sessionId && cs.TeacherId == teacherId);
        if (session == null)
        {
            TempData["Error"] = "Session not found or access denied";
            return RedirectToAction("ManageAttendance");
        }

        try
        {
            foreach (var student in students)
            {
                // Find existing attendance record or create new one
                var attendanceRecord = db.AttendanceRecords
                    .FirstOrDefault(ar => ar.ClassSessionId == sessionId && ar.StudentId == student.StudentId);

                if (attendanceRecord == null)
                {
                    // Create new record
                    attendanceRecord = new AttendanceRecord
                    {
                        ClassSessionId = sessionId,
                        StudentId = student.StudentId,
                        Date = DateTime.Now,
                        Status = student.AttendanceStatus,
                        Reason = student.Remarks
                    };
                    db.AttendanceRecords.Add(attendanceRecord);
                }
                else
                {
                    // Update existing record
                    attendanceRecord.Status = student.AttendanceStatus;
                    attendanceRecord.Reason = student.Remarks;
                    attendanceRecord.Date = DateTime.Now;
                }
            }

            db.SaveChanges();
            TempData["Success"] = "Attendance records updated successfully";
            return RedirectToAction("SessionAttendance", new { id = sessionId });
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error updating attendance: {ex.Message}";
            return RedirectToAction("SessionAttendance", new { id = sessionId });
        }
    }

    // Add a method for students to mark their own attendance with code
    [HttpPost]
    public IActionResult VerifyAttendanceCode(int sessionId, string code, string studentId)
    {
        try
        {
            // Verify the code matches and is not expired
            if (_attendanceCodes.TryGetValue(sessionId, out var codeInfo) &&
                codeInfo.Code == code &&
                codeInfo.Expiration > DateTime.Now)
            {
                // Mark student as present
                var attendanceRecord = db.AttendanceRecords
                    .FirstOrDefault(ar => ar.ClassSessionId == sessionId && ar.StudentId == studentId);

                if (attendanceRecord == null)
                {
                    // Create new record
                    attendanceRecord = new AttendanceRecord
                    {
                        ClassSessionId = sessionId,
                        StudentId = studentId,
                        Date = DateTime.Now,
                        Status = "Present",
                        Reason = "Self-marked with code"
                    };
                    db.AttendanceRecords.Add(attendanceRecord);
                }
                else
                {
                    // Update existing record
                    attendanceRecord.Status = "Present";
                    attendanceRecord.Date = DateTime.Now;
                }

                db.SaveChanges();
                return Json(new { success = true, message = "Attendance marked successfully" });
            }
            else
            {
                return Json(new { success = false, message = "Invalid or expired code" });
            }
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    // GET: Teacher/ManageAttendance
    public IActionResult ManageAttendance()
    {
        // Get the current teacher's ID from claims
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(teacherId))
        {
            return RedirectToAction("Login", "Account");
        }

        // Get all class sessions for this teacher
        var allSessions = db.ClassSessions
            .Include(cs => cs.ClassSchedule)
            .Include(cs => cs.Classroom)
            .Include(cs => cs.Subject)
            .Where(cs => cs.TeacherId == teacherId)
            .ToList();

        // Check if each session has attendance records
        var sessionIds = allSessions.Select(s => s.Id).ToList();
        var sessionsWithAttendance = db.AttendanceRecords
            .Where(ar => sessionIds.Contains(ar.ClassSessionId) &&
                   (ar.Status == "Present" || ar.Status == "Late" ||
                    ar.Status == "Absent"))
            .GroupBy(ar => ar.ClassSessionId)
            .Select(g => new { SessionId = g.Key, Count = g.Count() })
            .ToDictionary(x => x.SessionId, x => x.Count);

        // Get attendance statistics for each session
        var sessionsWithStats = allSessions.Select(s =>
        {
            var attendanceRecords = db.AttendanceRecords
                .Where(ar => ar.ClassSessionId == s.Id &&
                       (ar.Status == "Present" || ar.Status == "Late" ||
                        ar.Status == "Absent"))
                .ToList();

            var presentCount = attendanceRecords.Count(ar => ar.Status == "Present");
            var lateCount = attendanceRecords.Count(ar => ar.Status == "Late");
            var absentCount = attendanceRecords.Count(ar => ar.Status == "Absent");
            var excusedCount = attendanceRecords.Count(ar => ar.Status == "Excused");

            var totalStudents = db.ClassroomStudents
                .Where(cs => cs.ClassroomId == s.ClassroomId)
                .Count();

            // Create the view model - Status is calculated automatically via the property
            return new ClassSessionDetailVM
            {
                SessionId = s.Id,
                ClassroomId = s.ClassroomId,
                GradeCode = s.Classroom.GradeCode,
                SessionDate = s.SessionDate,
                StartTime = s.ClassSchedule.StartTime,
                EndTime = s.ClassSchedule.EndTime,
                SubjectName = s.Subject.Name,
                SubjectId = s.SubjectId,
                IsCancelled = s.IsCancelled,
                CancellationReason = s.CancellationReason,
                HasAttendanceRecords = attendanceRecords.Any(),
                AttendanceStats = new Dictionary<string, int>
        {
            { "Present", presentCount },
            { "Late", lateCount },
            { "Absent", absentCount },
            { "Total", totalStudents }
        }
            };
        }).ToList();

        // Group sessions by month for easier navigation
        var today = DateOnly.FromDateTime(DateTime.Now);
        var groupedSessions = sessionsWithStats
            .GroupBy(s => new { s.SessionDate.Year, s.SessionDate.Month })
            .OrderByDescending(g => g.Key.Year)
            .ThenByDescending(g => g.Key.Month)
            .ToDictionary(
                g => new DateTime(g.Key.Year, g.Key.Month, 1),
                g => g.OrderByDescending(s => s.SessionDate).ToList()
            );

        // Create view model
        var viewModel = new CheckAttendanceVM
        {
            GroupedSessions = groupedSessions,
            CurrentDate = today
        };

        return View(viewModel);
    }

    // GET: Teacher/ManageAttendanceDetails/5
    public IActionResult ManageAttendanceDetails(int id)
    {
        // Get the current teacher's ID from claims
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(teacherId))
        {
            return RedirectToAction("Login", "Account");
        }

        // Get the class session with related data
        var session = db.ClassSessions
            .Include(cs => cs.ClassSchedule)
            .Include(cs => cs.Classroom)
            .Include(cs => cs.Subject)
            .FirstOrDefault(cs => cs.Id == id && cs.TeacherId == teacherId);

        if (session == null)
        {
            TempData["Error"] = "Session not found or you don't have access.";
            return RedirectToAction("ManageAttendance");
        }

        // Get all students enrolled in the class
        var students = db.ClassroomStudents
            .Include(cs => cs.Student)
            .Where(cs => cs.ClassroomId == session.ClassroomId)
            .Select(cs => cs.Student)
            .ToList();

        // Get attendance records for this session
        var attendanceRecords = db.AttendanceRecords
            .Where(ar => ar.ClassSessionId == id)
            .ToDictionary(ar => ar.StudentId, ar => ar);

        // Create student attendance view models
        var studentVMs = students.Select(s => new StudentAttendanceVM
        {
            StudentId = s.Id,
            Name = s.Name,
            AttendanceStatus = attendanceRecords.ContainsKey(s.Id) ? attendanceRecords[s.Id].Status : "Absent",
            TimeRecorded = attendanceRecords.ContainsKey(s.Id) ? attendanceRecords[s.Id].Date : null,
            Remarks = attendanceRecords.ContainsKey(s.Id) ? attendanceRecords[s.Id].Reason : null,
            IsEditable = false // View only mode
        }).ToList();

        // Create summary statistics
        var presentCount = studentVMs.Count(s => s.AttendanceStatus == "Present");
        var lateCount = studentVMs.Count(s => s.AttendanceStatus == "Late");
        var absentCount = studentVMs.Count(s => s.AttendanceStatus == "Absent");

        // Create view model
        var viewModel = new AttendanceDetailsVM
        {
            SessionId = session.Id,
            ClassroomId = session.ClassroomId,
            GradeCode = session.Classroom.GradeCode,
            SessionDate = session.SessionDate,
            StartTime = session.ClassSchedule.StartTime,
            EndTime = session.ClassSchedule.EndTime,
            SubjectName = session.Subject.Name,
            Students = studentVMs,
            Stats = new Dictionary<string, int>
    {
        { "Present", presentCount },
        { "Late", lateCount },
        { "Absent", absentCount },
        { "Total", students.Count }
    }
        };

        return View(viewModel);
    }
    [HttpGet]
    public IActionResult GetAttendanceByDate(string date)
    {
        // Get the current teacher's ID from claims
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(teacherId))
        {
            return Json(new { success = false, message = "Authentication required" });
        }

        try
        {
            if (string.IsNullOrEmpty(date))
            {
                return Json(new { success = false, message = "Date parameter is required." });
            }

            // Parse date explicitly using invariant culture to avoid locale issues
            if (!DateTime.TryParseExact(
                date,
                new[] { "yyyy-MM-dd", "MM/dd/yyyy", "dd/MM/yyyy", "yyyy/MM/dd" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime parsedDate))
            {
                return Json(new { success = false, message = $"Could not parse date format: '{date}'. Please use YYYY-MM-DD format." });
            }

            // Convert to DateOnly
            var dateOnly = DateOnly.FromDateTime(parsedDate);

            // Get all class sessions for this teacher on the specified date
            var sessions = db.ClassSessions
                .Include(cs => cs.ClassSchedule)
                .Include(cs => cs.Classroom)
                .Include(cs => cs.Subject)
                .Where(cs => cs.TeacherId == teacherId && cs.SessionDate == dateOnly)
                .ToList();

            // Check attendance records for each session
            var sessionIds = sessions.Select(s => s.Id).ToList();
            var attendanceRecords = db.AttendanceRecords
                .Where(ar => sessionIds.Contains(ar.ClassSessionId) &&
                      (ar.Status == "Present" || ar.Status == "Late" ||
                       ar.Status == "Absent"))
                .ToList();

            // Group attendance records by session
            var attendanceBySession = attendanceRecords
                .GroupBy(ar => ar.ClassSessionId)
                .ToDictionary(g => g.Key, g => g.ToList());

            // Create the response
            var sessionData = sessions.Select<ClassSession, object>(s => {
                try
                {
                    // Calculate attendance stats
                    var sessionAttendance = attendanceBySession.ContainsKey(s.Id) ? attendanceBySession[s.Id] : new List<AttendanceRecord>();
                    var presentCount = sessionAttendance.Count(ar => ar.Status == "Present");
                    var lateCount = sessionAttendance.Count(ar => ar.Status == "Late");
                    var absentCount = sessionAttendance.Count(ar => ar.Status == "Absent");

                    // Get total student count in class
                    var totalStudents = db.ClassroomStudents
                        .Count(cs => cs.ClassroomId == s.ClassroomId);

                    // Format TimeSpan values safely
                    int startHour = s.ClassSchedule.StartTime.Hours;
                    int startMinute = s.ClassSchedule.StartTime.Minutes;
                    int endHour = s.ClassSchedule.EndTime.Hours;
                    int endMinute = s.ClassSchedule.EndTime.Minutes;

                    string startTime = $"{startHour:D2}:{startMinute:D2}";
                    string endTime = $"{endHour:D2}:{endMinute:D2}";
                    string timeDisplay = $"{startTime} - {endTime}";

                    // Create a ClassSessionDetailVM to get the status
                    var sessionDetail = new ClassSessionDetailVM
                    {
                        SessionId = s.Id,
                        SessionDate = s.SessionDate,
                        StartTime = s.ClassSchedule.StartTime,
                        EndTime = s.ClassSchedule.EndTime,
                        IsCancelled = s.IsCancelled
                    };

                    return new
                    {
                        sessionId = s.Id,
                        date = s.SessionDate.ToString("yyyy-MM-dd"),
                        dayOfWeek = s.SessionDate.DayOfWeek.ToString(),
                        startTime = startTime,
                        endTime = endTime,
                        timeDisplay = timeDisplay,
                        gradeCode = s.Classroom.GradeCode,
                        subjectName = s.Subject.Name,
                        subjectId = s.SubjectId,
                        isCancelled = s.IsCancelled,
                        cancellationReason = s.CancellationReason,
                        hasAttendanceRecords = sessionAttendance.Any(),
                        status = sessionDetail.Status, // Include the calculated status
                        stats = new
                        {
                            present = presentCount,
                            late = lateCount,
                            absent = absentCount,
                            total = totalStudents
                        }
                    };
                }
                catch (Exception ex)
                {
                    // Log the exception but return a valid object to prevent array serialization issues
                    Console.WriteLine($"Error processing session {s.Id}: {ex.Message}");
                    return new
                    {
                        sessionId = s.Id,
                        error = ex.Message,
                        date = s.SessionDate.ToString("yyyy-MM-dd"),
                        dayOfWeek = s.SessionDate.DayOfWeek.ToString(),
                        startTime = "00:00",
                        endTime = "00:00",
                        timeDisplay = "Error",
                        gradeCode = s.Classroom?.GradeCode ?? "Unknown",
                        subjectName = s.Subject?.Name ?? "Unknown",
                        subjectId = s.SubjectId,
                        isCancelled = true,
                        cancellationReason = "Error loading data",
                        hasAttendanceRecords = false,
                        status = "Error",
                        stats = new
                        {
                            present = 0,
                            late = 0,
                            absent = 0,
                            total = 0
                        }
                    };
                }
            }).ToList();

            return Json(new
            {
                success = true,
                sessions = sessionData
            });
        }
        catch (Exception ex)
        {
            return Json(new
            {
                success = false,
                message = $"Error: {ex.Message}",
                stackTrace = ex.StackTrace,
                source = ex.Source,
                targetSite = ex.TargetSite?.ToString() ?? "unknown"
            });
        }
    }


}
