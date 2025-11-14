using Demo.Models;
using Demo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;
using X.PagedList;
using X.PagedList.Extensions;

namespace Demo.Controllers;

[Authorize(Roles = "Teacher")]
public class TeacherController : Controller
{
    private readonly DB db;
    private readonly Helper hp;
    private readonly AttendanceCodeService _attendanceCodeService;

    public TeacherController(DB db, Helper hp, AttendanceCodeService attendanceCodeService)
    {
        this.db = db;
        this.hp = hp;
        _attendanceCodeService = attendanceCodeService;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        base.OnActionExecuting(context);

        if (!User.Identity.IsAuthenticated || context.Result != null)
            return;

        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(teacherId))
        {
            var teacher = db.Teachers.FirstOrDefault(t => t.Id == teacherId);
            if (teacher != null && teacher.Status != "Active")
            {
                TempData["AccessDeniedReason"] = "Your account has been deactivated. Please contact administration for assistance.";
                context.Result = RedirectToAction("AccessDenied", "Account");
            }
        }
    }

    public IActionResult Index()
    {
        return View();
    }

    // GET: Teacher/ViewSchedule
    public IActionResult ViewSchedule()
    {
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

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
        var currentWeekStart = today.AddDays(-(int)today.DayOfWeek); // Get Sunday
        var currentWeekEnd = currentWeekStart.AddDays(6); // Get Saturday

        // Get teacher's schedules
        var schedules = db.ClassSchedules
            .Where(cs => cs.TeacherId == teacherId && cs.Status == "Active")
            .Include(cs => cs.Subject)
            .Include(cs => cs.Classroom)
            .Include(cs => cs.Term)
            .Select(s => new ClassScheduleVM
            {
                Id = s.Id,
                DayOfWeek = s.DayOfWeek,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                SubjectName = s.Subject.Name,
                TeacherName = teacher.Name, // Set to teacher's own name
                ClassroomGradeCode = s.Classroom.GradeCode,
                Status = s.Status,
                TermName = s.Term.Name
            })
            .ToList();

        // Set the current week info for the view
        ViewBag.CurrentDisplayDate = currentWeekStart;
        ViewBag.CurrentWeekStart = currentWeekStart.ToString("yyyy-MM-dd");
        ViewBag.CurrentWeekEnd = currentWeekEnd.ToString("yyyy-MM-dd");

        return View(schedules);
    }

    // GET: Teacher/GetTimetableForWeek
    public IActionResult GetTimetableForWeek(string weekStartDate)
    {
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(teacherId))
        {
            return Content("User not authenticated", "text/html");
        }

        // Parse the week start date
        DateTime startDate;
        if (!DateTime.TryParse(weekStartDate, out startDate))
        {
            startDate = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek); // Get Sunday
        }

        // Get week range
        var endDate = startDate.AddDays(6);
        DateOnly startDateOnly = DateOnly.FromDateTime(startDate);
        DateOnly endDateOnly = DateOnly.FromDateTime(endDate);

        // Use the helper method to get filtered schedules
        var schedules = hp.GetTimetableData("teacher", teacherId, startDate, endDate);

        // Set ViewBag data for the partial view
        ViewBag.CurrentDisplayDate = startDate;

        return PartialView("_TimeTablePartial", schedules);
    }

    // GET: Teacher/GetScheduleDetails
    public IActionResult GetScheduleDetails(string weekStartDate)
    {
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(teacherId))
        {
            return Content("<tr><td colspan='4' class='text-center'>User not authenticated</td></tr>", "text/html");
        }

        // Parse the week start date
        DateTime startDate;
        if (!DateTime.TryParse(weekStartDate, out startDate))
        {
            startDate = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
        }

        // Get week end date
        var endDate = startDate.AddDays(6);
        DateOnly startDateOnly = DateOnly.FromDateTime(startDate);
        DateOnly endDateOnly = DateOnly.FromDateTime(endDate);

        try
        {
            var daysOfWeek = new[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
            var html = "";

            // Get regular schedules
            var regularSchedules = db.ClassSchedules
                .Include(cs => cs.Subject)
                .Include(cs => cs.Classroom)
                .Include(cs => cs.Term)
                .Where(cs => cs.TeacherId == teacherId &&
                       cs.Status == "Active" &&
                       cs.Term.StartDate <= endDateOnly &&
                       cs.Term.EndDate >= startDateOnly)
                .ToList();

            // Get special sessions for this week
            var specialSessions = db.ClassSessions
                .Include(cs => cs.Subject)
                .Include(cs => cs.Classroom)
                .Include(cs => cs.ClassSchedule)
                .Where(cs => cs.TeacherId == teacherId &&
                       cs.SessionDate >= startDateOnly &&
                       cs.SessionDate <= endDateOnly &&
                       !cs.IsCancelled &&
                       (cs.ClassSchedule.Status == "Special" || cs.ClassSchedule.Status == "SpecialSession"))
                .ToList();

            // Process regular schedules
            foreach (var schedule in regularSchedules.OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime))
            {
                html += $@"<tr>
                <td>{daysOfWeek[(int)schedule.DayOfWeek]}</td>
                <td>{schedule.StartTime.ToString(@"hh\:mm")} - {schedule.EndTime.ToString(@"hh\:mm")}</td>
                <td>{schedule.Subject?.Name ?? "Unknown"}</td>
                <td>{schedule.Classroom?.GradeCode ?? "Unknown"}</td>
              </tr>";
            }

            // Process special sessions
            foreach (var session in specialSessions.OrderBy(s => s.SessionDate).ThenBy(s => s.ClassSchedule.StartTime))
            {
                html += $@"<tr class='special-session'>
                <td>{daysOfWeek[(int)session.SessionDate.DayOfWeek]} <span class='badge bg-primary'>Special</span></td>
                <td>{session.ClassSchedule.StartTime.ToString(@"hh\:mm")} - {session.ClassSchedule.EndTime.ToString(@"hh\:mm")}</td>
                <td>{session.Subject?.Name ?? "Unknown"}</td>
                <td>{session.Classroom?.GradeCode ?? "Unknown"}</td>
              </tr>";
            }

            if (string.IsNullOrEmpty(html))
            {
                html = "<tr><td colspan='4' class='text-center'>No schedules found for this week</td></tr>";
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

    // GET: Teacher/ManageAttendance
    public IActionResult ManageAttendance()
    {
        // Get the current teacher's ID from claims
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(teacherId))
        {
            return RedirectToAction("AccessDenied", "Account");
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

    public IActionResult UpcomingClasses()
    {
        // Get the current teacher's ID from claims
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Get current and upcoming sessions for this teacher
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

        // Get only the next 12 upcoming/current sessions
        var upcomingAndCurrentSessions = allSessions
            .Where(s => s.SessionDate >= today && !s.IsCancelled)
            .Select(s => new ClassSessionDetailVM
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
            })
            .OrderBy(s => s.SessionDate)
            .ThenBy(s => s.StartTime)
            .Take(12) // Show only the next 12 sessions 
            .ToList();

        // Create the view model with these sessions
        var viewModel = new TeacherClassSessionsVM
        {
            UpcomingAndCurrentSessions = upcomingAndCurrentSessions,
            CurrentDateTime = DateTime.Now
        };

        // Set total count for display purposes
        ViewBag.TotalSessions = allSessions.Count(s => s.SessionDate >= today && !s.IsCancelled);
        ViewBag.DisplayedSessions = upcomingAndCurrentSessions.Count;

        return View(viewModel);
    }

    // GET: Teacher/GetAttendanceByDate
    [HttpGet]
    public IActionResult GetAttendanceByDate(string date)
    {
        try
        {
            // Get current teacher ID
            var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Parse the date
            if (!DateOnly.TryParse(date, out DateOnly selectedDate))
            {
                selectedDate = DateOnly.FromDateTime(DateTime.Today);
            }

            // Get all class sessions for this teacher on the selected date
            var sessions = db.ClassSessions
                .Include(cs => cs.ClassSchedule)
                .Include(cs => cs.Classroom)
                .Include(cs => cs.Subject)
                .Where(cs => cs.TeacherId == teacherId && cs.SessionDate == selectedDate)
                .ToList();

            // Format the sessions for the frontend
            var formattedSessions = sessions.Select(s =>
            {
                // Get attendance stats
                var attendanceRecords = db.AttendanceRecords
                    .Where(ar => ar.ClassSessionId == s.Id)
                    .ToList();

                int presentCount = attendanceRecords.Count(ar => ar.Status == "Present");
                int lateCount = attendanceRecords.Count(ar => ar.Status == "Late");
                int absentCount = attendanceRecords.Count(ar => ar.Status == "Absent");

                int totalStudents = db.Students
                        .Count(st => st.Status == "Active" && db.ClassroomStudents
                        .Any(cs => cs.StudentId == st.Id && cs.ClassroomId == s.ClassroomId));  

                return new
                {
                    sessionId = s.Id,
                    date = selectedDate.ToString("MMMM d, yyyy"),
                    timeDisplay = $"{s.ClassSchedule.StartTime:hh\\:mm} - {s.ClassSchedule.EndTime:hh\\:mm}",
                    gradeCode = s.Classroom?.GradeCode ?? "Unknown",
                    subjectName = s.Subject?.Name ?? "Unknown",
                    status = DetermineSessionStatus(s.SessionDate, s.ClassSchedule.StartTime, s.ClassSchedule.EndTime),
                    isCancelled = s.IsCancelled,
                    hasAttendanceRecords = attendanceRecords.Any(),
                    stats = new
                    {
                        present = presentCount,
                        late = lateCount,
                        absent = absentCount,
                        total = totalStudents
                    }
                };
            }).ToList();

            return Json(new { success = true, sessions = formattedSessions });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
        }
    }

    // Helper method to determine session status (reused from your existing code)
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

    // GET: Teacher/SessionAttendance/
    public IActionResult SessionAttendance(int id, string returnTo = null)
    {
        // Get the current teacher's ID from claims
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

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

        // Check if attendance code exists and is still valid
        string code = session.AttendanceCode ?? "";
        DateTime expirationTime = DateTime.MinValue;
        bool hasActiveCode = false;
        bool isCodeExpired = true;

        // First check if there's a valid code in the database using the service
        if (_attendanceCodeService.HasValidCode(session.Id, out string validCode, out DateTime codeExpiration))
        {
            code = validCode;
            expirationTime = codeExpiration;
            hasActiveCode = true;
            isCodeExpired = false;
        }
        else if (!string.IsNullOrEmpty(code))
        {
            // Fall back to checking if the stored code is valid (using service validation)
            if (_attendanceCodeService.TryValidateCode(code, out var sessionInfo))
            {
                hasActiveCode = true;
                isCodeExpired = DateTime.Now > sessionInfo.Expiration;
                expirationTime = sessionInfo.Expiration;
            }
            else
            {
                // Code exists but is expired or invalid
                hasActiveCode = true;
                isCodeExpired = true;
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
            HasActiveCode = hasActiveCode,
            IsCodeExpired = isCodeExpired,
            CodeExpirationTime = expirationTime,
            // Only allow code generation during session time
            CanGenerateCode = isSessionActive && (!hasActiveCode || isCodeExpired)
        };

        if (!string.IsNullOrEmpty(returnTo))
        {
            TempData["ReturnTo"] = returnTo;
        }

        return View(viewModel);
    }

    // POST: Teacher/GenerateAttendanceCode
    [HttpPost]
    public IActionResult GenerateAttendanceCode(int sessionId)
    {
        // Get the current teacher's ID from claims
        var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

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
            // Check if session already has a valid code
            if (_attendanceCodeService.HasValidCode(sessionId, out string existingCode, out DateTime existingExpiration))
            {
                // Return the existing valid code
                return Json(new
                {
                    success = true,
                    code = existingCode,
                    expirationTime = existingExpiration.ToString("yyyy-MM-ddTHH:mm:ss"),
                    expirationDisplay = existingExpiration.ToString("hh:mm tt"),
                    message = "Using existing code"
                });
            }

            // Check if the session is currently active
            var sessionDate = session.SessionDate;
            var today = DateOnly.FromDateTime(DateTime.Now);
            var now = DateTime.Now.TimeOfDay;

            bool isSessionToday = sessionDate == today;
            bool isSessionActive = isSessionToday && now >= session.ClassSchedule.StartTime && now <= session.ClassSchedule.EndTime;

            if (!isSessionActive)
            {
                return Json(new { success = false, message = "Attendance codes can only be generated during active sessions." });
            }

            // Determine expiration time - either session end time or 15 minutes, whichever comes first
            var endTime = new DateTime(
                today.Year, today.Month, today.Day,
                session.ClassSchedule.EndTime.Hours,
                session.ClassSchedule.EndTime.Minutes,
                session.ClassSchedule.EndTime.Seconds
            );
            var expirationTime = endTime;

            // Generate and store code using service
            string code = _attendanceCodeService.GenerateCodeForSession(sessionId, expirationTime);

            // Store the code in the database
            session.AttendanceCode = code;
            db.SaveChanges();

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

    // POST: Teacher/UpdateAttendance
    [HttpPost]
    public IActionResult UpdateAttendance(int sessionId, string studentId, string status, string? remarks)
    {
        try
        {
            // Find existing attendance record or create a new one
            var record = db.AttendanceRecords
                .FirstOrDefault(ar => ar.StudentId == studentId && ar.ClassSessionId == sessionId);

            var session = db.ClassSessions
                .Include(cs => cs.Classroom)
                .Include(cs => cs.Subject)
                .Include(cs => cs.Teacher)
                .FirstOrDefault(cs => cs.Id == sessionId);

            if (session == null)
            {
                return Json(new { success = false, message = "Session not found" });
            }

            // Get student for notification purposes
            var student = db.Students.FirstOrDefault(s => s.Id == studentId);
            if (student == null)
            {
                return Json(new { success = false, message = "Student not found" });
            }

            if (record == null)
            {
                // Create new attendance record
                record = new AttendanceRecord
                {
                    ClassSessionId = sessionId,
                    StudentId = studentId,
                    Date = DateTime.Now,
                    Status = status,
                    Reason = remarks
                };
                db.AttendanceRecords.Add(record);
            }
            else
            {
                // Update existing record
                record.Status = status;
                record.Reason = remarks;
                record.Date = DateTime.Now;
            }

            db.SaveChanges();

            // Check if student is marked as late and has a parent email
            if (status == "Late" && !string.IsNullOrEmpty(student.ParentEmail))
            {
                // Send email notification to parent
                hp.SendLateAttendanceEmail(
                    student.ParentEmail,
                    student.Name,
                    session.Classroom.GradeCode,
                    session.Subject.Name,
                    session.SessionDate,
                    session.Teacher.Name
                );
            }

            return Json(new { success = true, status = status, timeRecorded = DateTime.Now.ToString("h:mm tt") });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"Error: {ex.Message}" });
        }
    }

    // POST: Teacher/BulkUpdateAttendance
    [HttpPost]
    public IActionResult BulkUpdateAttendance(int sessionId, List<StudentAttendanceVM> students, string returnTo = null)
    {
        try
        {
            if (students == null || !students.Any())
            {
                TempData["Error"] = "No attendance data received.";
                return RedirectToAction("AttendanceManagement", new { id = sessionId });
            }

            var session = db.ClassSessions
                .Include(cs => cs.Classroom)
                .Include(cs => cs.Subject)
                .Include(cs => cs.Teacher)
                .FirstOrDefault(cs => cs.Id == sessionId);

            if (session == null)
            {
                TempData["Error"] = "Session not found.";
                return RedirectToAction("SessionList");
            }

            int updatedCount = 0;

            foreach (var student in students)
            {
                // Find student for email notification purposes
                var studentInfo = db.Students.FirstOrDefault(s => s.Id == student.StudentId);

                // Find existing attendance record
                var record = db.AttendanceRecords
                    .FirstOrDefault(ar => ar.StudentId == student.StudentId && ar.ClassSessionId == sessionId);

                if (record == null)
                {
                    // Create new record
                    record = new AttendanceRecord
                    {
                        ClassSessionId = sessionId,
                        StudentId = student.StudentId,
                        Date = DateTime.Now,
                        Status = student.AttendanceStatus,
                        Reason = student.Remarks
                    };
                    db.AttendanceRecords.Add(record);
                }
                else
                {
                    // Check if status is changing to Late
                    bool becomingLate = record.Status != "Late" && student.AttendanceStatus == "Late";

                    // Update existing record
                    record.Status = student.AttendanceStatus;
                    record.Reason = student.Remarks;
                    record.Date = DateTime.Now;

                    // If status is changing to Late and student has parent email, send notification
                    if (becomingLate && studentInfo != null && !string.IsNullOrEmpty(studentInfo.ParentEmail))
                    {
                        hp.SendLateAttendanceEmail(
                            studentInfo.ParentEmail,
                            studentInfo.Name,
                            session.Classroom.GradeCode,
                            session.Subject.Name,
                            session.SessionDate,
                            session.Teacher.Name
                        );
                    }
                }

                updatedCount++;
            }

            db.SaveChanges();

            TempData["Success"] = $"Successfully updated attendance for {updatedCount} students.";
            return RedirectToAction("SessionAttendance", new { id = sessionId, returnTo = returnTo });
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error updating attendance: {ex.Message}";
            return RedirectToAction("SessionAttendance", new { id = sessionId, returnTo = returnTo });
        }
    }



    // POST: Teacher/VerifyAttendanceCode
    [HttpPost]
    public IActionResult VerifyAttendanceCode(int sessionId, string code, string studentId)
    {
        try
        {
            // Get the session
            var session = db.ClassSessions.FirstOrDefault(cs => cs.Id == sessionId);

            if (session == null)
            {
                return Json(new { success = false, message = "Session not found" });
            }

            // Verify the code matches what's stored in the database
            if (session.AttendanceCode == code &&
                _attendanceCodeService.TryValidateCode(code, out var sessionInfo) &&
                sessionInfo.SessionId == sessionId)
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

}