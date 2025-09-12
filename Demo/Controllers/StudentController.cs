using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Demo.Models;
using Demo.Services;
using System.Security.Claims;
using X.PagedList;
using X.PagedList.Extensions;

namespace Demo.Controllers;

[Authorize(Roles = "Student")]
public class StudentController : Controller
{
    private readonly DB db;
    private readonly Helper hp;
    private readonly AttendanceCodeService _attendanceCodeService;
    
    public StudentController(DB db, Helper hp, AttendanceCodeService attendanceCodeService)
    {
        this.db = db;
        this.hp = hp;
        _attendanceCodeService = attendanceCodeService;
    }
    
    // GET: Student/MarkAttendanceWithQR
    [HttpGet]
    public IActionResult MarkAttendanceWithQR(int? sessionId, string code, string data)
    {
        // Store parameters in TempData for post-login redirect
        if (sessionId.HasValue)
            TempData["QRSessionId"] = sessionId.Value;
        
        if (!string.IsNullOrEmpty(code))
            TempData["QRCode"] = code;
            
        if (!string.IsNullOrEmpty(data))
            TempData["QRData"] = data;
        
        // If user is already authenticated, process attendance
        if (User.Identity.IsAuthenticated && User.IsInRole("Student"))
        {
            return RedirectToAction("ProcessQRAttendance");
        }
        
        // Otherwise redirect to login
        return RedirectToAction("QRLogin", "Account");
    }
    
    // GET: Student/ProcessQRAttendance
    [Authorize(Roles = "Student")]
    public IActionResult ProcessQRAttendance()
    {
        int? sessionId = null;
        string code = null;
        string rawData = null;
        
        // Get session ID and code from TempData (multiple formats supported)
        if (TempData.TryGetValue("QRSessionId", out var sessionIdObj))
            sessionId = (int)sessionIdObj;
        
        if (TempData.TryGetValue("QRCode", out var codeObj))
            code = (string)codeObj;
            
        if (TempData.TryGetValue("QRData", out var dataObj))
            rawData = (string)dataObj;
        
        // If we have raw data but no structured data, try parsing
        if (string.IsNullOrEmpty(code) && !string.IsNullOrEmpty(rawData))
        {
            try
            {
                // Try to parse as JSON
                var dataDict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(rawData);
                if (dataDict != null)
                {
                    if (dataDict.TryGetValue("code", out var jsonCode) || 
                        dataDict.TryGetValue("attendanceCode", out jsonCode))
                    {
                        code = jsonCode;
                    }
                    
                    if (dataDict.TryGetValue("sessionId", out var jsonSessionId) || 
                        dataDict.TryGetValue("session", out jsonSessionId))
                    {
                        if (int.TryParse(jsonSessionId, out var sid))
                            sessionId = sid;
                    }
                }
            }
            catch
            {
                // Not valid JSON, try URL parameters
                try
                {
                    if (rawData.Contains("?") && rawData.Contains("="))
                    {
                        var query = rawData.Split('?')[1];
                        var pairs = query.Split('&');
                        foreach (var pair in pairs)
                        {
                            var parts = pair.Split('=');
                            if (parts.Length == 2)
                            {
                                if (parts[0].ToLower() == "sessionid" && int.TryParse(parts[1], out var sid))
                                    sessionId = sid;
                                else if (parts[0].ToLower() == "code")
                                    code = parts[1];
                            }
                        }
                    }
                }
                catch
                {
                    // Not URL format either
                }
            }
        }
        
        // Verify we have at least one piece of information
        if (!sessionId.HasValue && string.IsNullOrEmpty(code))
        {
            TempData["Error"] = "Missing session information. Please scan a valid QR code again.";
            return RedirectToAction("MarkAttendance");
        }
        
        // Get student ID from claims
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        try
        {
            // Try to find session either by ID or by code
            ClassSession session = null;
            
            if (sessionId.HasValue && !string.IsNullOrEmpty(code))
            {
                // We have both, validate with helper
                if (!hp.IsValidAttendanceCode(sessionId.Value, code, out session))
                {
                    TempData["Error"] = "Invalid or expired attendance code.";
                    return RedirectToAction("MarkAttendance");
                }
            }
            else if (sessionId.HasValue)
            {
                // We only have session ID, find it
                session = db.ClassSessions
                    .Include(cs => cs.Classroom)
                    .Include(cs => cs.Subject)
                    .FirstOrDefault(cs => cs.Id == sessionId.Value);
                    
                if (session == null)
                {
                    TempData["Error"] = "Invalid session.";
                    return RedirectToAction("MarkAttendance");
                }
            }
            else if (!string.IsNullOrEmpty(code))
            {
                // We only have code, find sessions with this code
                session = db.ClassSessions
                    .Include(cs => cs.Classroom)
                    .Include(cs => cs.Subject)
                    .FirstOrDefault(cs => cs.AttendanceCode == code);
                    
                if (session == null)
                {
                    TempData["Error"] = "Invalid attendance code.";
                    return RedirectToAction("MarkAttendance");
                }
            }
            
            // Check if the code is expired or session is invalid
            if (session == null || 
                !_attendanceCodeService.TryValidateCode(code, out var sessionInfo) ||
                sessionInfo.Expiration <= DateTime.Now)
            {
                TempData["Error"] = "Invalid or expired attendance code.";
                return RedirectToAction("MarkAttendance");
            }
                
            // Check if student is enrolled in this class
            bool isEnrolled = db.ClassroomStudents
                .Any(cs => cs.ClassroomId == session.ClassroomId && cs.StudentId == studentId);
                
            if (!isEnrolled)
            {
                TempData["Error"] = "You are not enrolled in this class.";
                return RedirectToAction("MarkAttendance");
            }
            
            // Check if attendance is already recorded
            var existingRecord = db.AttendanceRecords
                .FirstOrDefault(ar => ar.ClassSessionId == session.Id && ar.StudentId == studentId);
                
            if (existingRecord != null)
            {
                // Update existing record
                existingRecord.Status = "Present";
                existingRecord.Date = DateTime.Now;
                existingRecord.Reason = "Marked via QR code";
            }
            else
            {
                // Create new record
                db.AttendanceRecords.Add(new AttendanceRecord
                {
                    ClassSessionId = session.Id,
                    StudentId = studentId,
                    Date = DateTime.Now,
                    Status = "Present",
                    Reason = "Marked via QR code"
                });
            }
            
            db.SaveChanges();
            
            TempData["Success"] = $"Attendance marked successfully for {session.Subject.Name} class.";
            return RedirectToAction("ViewAttendance");
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error marking attendance: {ex.Message}";
            return RedirectToAction("MarkAttendance");
        }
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

        // Find a class session with this code
        var session = db.ClassSessions
            .Include(cs => cs.Classroom)
            .FirstOrDefault(cs => cs.AttendanceCode == model.AttendanceCode);

        if (session == null)
        {
            ModelState.AddModelError("AttendanceCode", "Invalid attendance code.");
            return View(model);
        }

        // Check if code is valid in the service (validates expiration time)
        if (!_attendanceCodeService.TryValidateCode(model.AttendanceCode, out var sessionInfo) ||
            sessionInfo.Expiration <= DateTime.Now)
        {
            ModelState.AddModelError("AttendanceCode", "Expired attendance code.");
            return View(model);
        }

        int sessionId = session.Id;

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

    public IActionResult ViewAttendance(string date = null, string subject = "all", string status = "all", int page = 1)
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

        // Get current date and time for filtering out future sessions and checking ongoing sessions
        var currentDate = DateOnly.FromDateTime(DateTime.Today);
        var currentTime = DateTime.Now.TimeOfDay;

        // Get attendance summaries
        var attendanceSummaries = new List<ClassAttendanceSummaryVM>();

        // Track all past sessions where this student should have attendance
        var allPastSessions = new List<ClassSession>();
        var ongoingSessions = new List<ClassSession>();

        foreach (var classroom in classrooms)
        {
            // Get all class sessions for this classroom UP TO CURRENT DATE
            var sessions = db.ClassSessions
                .Include(cs => cs.Subject)
                .Include(cs => cs.Teacher)
                .Include(cs => cs.ClassSchedule)
                .Where(cs => cs.ClassroomId == classroom.Id &&
                      !cs.IsCancelled &&
                      cs.SessionDate <= currentDate) // Only include sessions up to current date
                .ToList();

            // Separate past and ongoing sessions
            foreach (var session in sessions)
            {
                // Check if this is an ongoing session
                bool isOngoing = session.SessionDate == currentDate &&
                                 currentTime >= session.ClassSchedule.StartTime &&
                                 currentTime <= session.ClassSchedule.EndTime;

                if (isOngoing)
                {
                    ongoingSessions.Add(session);
                }
                else if (session.SessionDate < currentDate ||
                        (session.SessionDate == currentDate && currentTime > session.ClassSchedule.EndTime))
                {
                    allPastSessions.Add(session);
                }
            }

            if (!sessions.Any())
                continue;

            // Get attendance records for this student in these sessions
            var attendanceRecords = db.AttendanceRecords
                .Where(ar => ar.StudentId == studentId &&
                       sessions.Select(s => s.Id).Contains(ar.ClassSessionId))
                .ToList();

            // Calculate stats - only counting recorded attendance
            int totalSessions = sessions.Count;
            int presentCount = attendanceRecords.Count(ar => ar.Status == "Present");
            int lateCount = attendanceRecords.Count(ar => ar.Status == "Late");
            int absentCount = attendanceRecords.Count(ar => ar.Status == "Absent");

            // Calculate attendance percentage based on recorded attendance only
            int recordedSessions = presentCount + lateCount + absentCount;
            double attendancePercentage = recordedSessions > 0
                ? Math.Round(((double)(presentCount + lateCount) / recordedSessions) * 100, 1)
                : 0;

            var subjectName = sessions.FirstOrDefault()?.Subject?.Name ?? "Unknown Subject";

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

        // Ensure all past sessions (not ongoing) have attendance records
        // Create a list of session IDs that already have attendance records
        var existingAttendanceSessionIds = db.AttendanceRecords
            .Where(ar => ar.StudentId == studentId)
            .Select(ar => ar.ClassSessionId)
            .ToList();

        // Find past sessions that should have attendance but don't - excluding ongoing sessions
        var missingSessions = allPastSessions
            .Where(s => !existingAttendanceSessionIds.Contains(s.Id))
            .ToList();

        // Create "Absent" records for all missing PAST sessions
        foreach (var session in missingSessions)
        {
            db.AttendanceRecords.Add(new AttendanceRecord
            {
                ClassSessionId = session.Id,
                StudentId = studentId,
                Status = "Absent",
                Date = DateTime.Now,
                Reason = "Does not attend the class"
            });
        }

        // Fix reasons for Present records - update any present record to have reason "None" 
        var presentRecords = db.AttendanceRecords
            .Where(ar => ar.StudentId == studentId && ar.Status == "Present")
            .ToList();

        foreach (var record in presentRecords)
        {
            // Only update if the reason is not already "None"
            if (record.Reason != "None")
            {
                record.Reason = "None";
            }
        }

        // Save all the new attendance records and updates
        if (missingSessions.Any() || presentRecords.Any())
        {
            db.SaveChanges();
        }

        // Now continue with the original logic to get and filter attendance records
        var query = db.AttendanceRecords
            .Include(ar => ar.ClassSession)
                .ThenInclude(cs => cs.Subject)
            .Include(ar => ar.ClassSession)
                .ThenInclude(cs => cs.Classroom)
            .Include(ar => ar.ClassSession)
                .ThenInclude(cs => cs.Teacher)
            .Include(ar => ar.ClassSession)
                .ThenInclude(cs => cs.ClassSchedule)
            .Where(ar => ar.StudentId == studentId)
            .AsQueryable();

        // Apply date filter if specified
        if (!string.IsNullOrEmpty(date) && DateTime.TryParse(date, out DateTime filterDate))
        {
            var dateOnly = DateOnly.FromDateTime(filterDate);
            query = query.Where(ar => DateOnly.FromDateTime(ar.Date) == dateOnly);
            ViewBag.SelectedDate = filterDate;
        }

        // Apply subject filter if specified
        if (!string.IsNullOrEmpty(subject) && subject != "all")
        {
            query = query.Where(ar => ar.ClassSession.Subject.Name == subject);
            ViewBag.SelectedSubject = subject;
        }

        // Apply status filter if specified
        if (!string.IsNullOrEmpty(status) && status != "all")
        {
            query = query.Where(ar => ar.Status == status);
            ViewBag.SelectedStatus = status;
        }

        // Get total count before pagination
        int totalRecords = query.Count();
        ViewBag.TotalRecords = totalRecords;

        // Apply ordering
        query = query.OrderByDescending(ar => ar.Date);

        // Convert to view model with pagination
        const int pageSize = 10;
        var records = query
            .Select(ar => new AttendanceRecordDetailVM
            {
                Id = ar.Id,
                Date = ar.Date,
                Status = ar.Status,
                Reason = ar.Reason,
                ClassroomId = ar.ClassSession.ClassroomId,
                SubjectName = ar.ClassSession.Subject.Name,
                GradeCode = ar.ClassSession.Classroom.GradeCode,
                TeacherName = ar.ClassSession.Teacher.Name,
                // Fix the TimeSpan formatting issue with a safer approach
                SessionPeriod = $"{ar.ClassSession.ClassSchedule.StartTime.Hours:D2}:{ar.ClassSession.ClassSchedule.StartTime.Minutes:D2} - " +
                                $"{ar.ClassSession.ClassSchedule.EndTime.Hours:D2}:{ar.ClassSession.ClassSchedule.EndTime.Minutes:D2}"
            })
            .ToPagedList(page, pageSize);

        // Get all distinct subjects for this student's attendance records
        var availableSubjects = db.AttendanceRecords
            .Where(ar => ar.StudentId == studentId)
            .Include(ar => ar.ClassSession)
            .ThenInclude(cs => cs.Subject)
            .Select(ar => ar.ClassSession.Subject.Name)
            .Distinct()
            .OrderBy(s => s)
            .ToList();

        ViewBag.AvailableSubjects = availableSubjects;

        // Store attendance summaries in ViewBag
        ViewBag.AttendanceSummaries = attendanceSummaries;

        return View(records);
    }

    // GET: Student/GetTimetableForWeek
    [HttpGet]
    public IActionResult GetTimetableForWeek(string studentId, string weekStartDate)
    {
        try
        {
            // Get currently logged-in student ID if not provided
            if (string.IsNullOrEmpty(studentId))
            {
                studentId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(studentId))
                {
                    return PartialView("_ErrorPartial", "Student ID not found");
                }
            }

            // Get week range
            var (startDate, endDate) = hp.GetWeekRange(weekStartDate);

            // Get timetable data
            var schedules = hp.GetTimetableData("student", studentId, startDate, endDate);

            // Set the week start date for the view to use
            ViewBag.CurrentDisplayDate = startDate;

            return PartialView("_TimeTablePartial", schedules);
        }
        catch (Exception ex)
        {
            // Log the full exception details
            Console.WriteLine($"Error in GetTimetableForWeek: {ex}");

            // Return a user-friendly error message
            return PartialView("_ErrorPartial", $"Error loading timetable: {ex.Message}");
        }
    }

    // GET: Student/GetScheduleDetails
    public IActionResult GetScheduleDetails(string studentId, string weekStartDate)
    {
        try
        {
            if (string.IsNullOrEmpty(studentId))
            {
                studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(studentId))
                {
                    return Content("<tr><td colspan='5' class='text-center'>Student ID not found</td></tr>", "text/html");
                }
            }

            DateOnly startDate;
            if (!DateOnly.TryParse(weekStartDate, out startDate))
            {
                startDate = DateOnly.FromDateTime(DateTime.Today);
            }

            var endDate = startDate.AddDays(6);

            // Get all the student's classrooms
            var classrooms = db.ClassroomStudents
                .Where(cs => cs.StudentId == studentId)
                .Select(cs => cs.Classroom)
                .Where(c => c.Status == "Active")
                .ToList();

            if (!classrooms.Any())
            {
                return Content("<tr><td colspan='5' class='text-center'>You're not enrolled in any active classes</td></tr>", "text/html");
            }

            var classroomIds = classrooms.Select(c => c.Id).ToList();
            var daysOfWeek = new[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
            var html = "";

            // Get both regular schedules and special sessions for this week
            var regularSchedules = db.ClassSchedules
                .Include(cs => cs.Subject)
                .Include(cs => cs.Teacher)
                .Include(cs => cs.Classroom)
                .Where(cs => classroomIds.Contains(cs.ClassroomId) &&
                        cs.Status == "Active" &&
                        cs.Term.StartDate <= endDate &&
                        cs.Term.EndDate >= startDate)
                .ToList();

            // Get all special sessions for this week (explicitly scheduled sessions)
            var specialSessions = db.ClassSessions
                .Include(cs => cs.Subject)
                .Include(cs => cs.Teacher)
                .Include(cs => cs.Classroom)
                .Include(cs => cs.ClassSchedule)
                .Where(cs => classroomIds.Contains(cs.ClassroomId) &&
                        cs.SessionDate >= startDate &&
                        cs.SessionDate <= endDate &&
                        !cs.IsCancelled &&
                        (cs.ClassSchedule.Status == "Special" || cs.ClassSchedule.Status == "SpecialSession"))
                .ToList();

            // Process regular schedules
            foreach (var schedule in regularSchedules.OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime))
            {
                html += $@"<tr class='schedule-row' data-classroom-id='{schedule.ClassroomId}'>
                    <td>{daysOfWeek[(int)schedule.DayOfWeek]}</td>
                    <td>{schedule.StartTime.ToString(@"hh\:mm")} - {schedule.EndTime.ToString(@"hh\:mm")}</td>
                    <td>{schedule.Subject?.Name ?? "Unknown"}</td>
                    <td>{schedule.Classroom?.GradeCode ?? "Unknown"}</td>
                    <td>{schedule.Teacher?.Name ?? "Unknown"}</td>
                  </tr>";
            }

            // Process special sessions
            foreach (var session in specialSessions.OrderBy(s => s.SessionDate).ThenBy(s => s.ClassSchedule.StartTime))
            {
                html += $@"<tr class='schedule-row special-session' data-classroom-id='{session.ClassroomId}'>
                    <td>{daysOfWeek[(int)session.SessionDate.DayOfWeek]} <span class='badge bg-primary'>Special</span></td>
                    <td>{session.ClassSchedule.StartTime.ToString(@"hh\:mm")} - {session.ClassSchedule.EndTime.ToString(@"hh\:mm")}</td>
                    <td>{session.Subject?.Name ?? "Unknown"}</td>
                    <td>{session.Classroom?.GradeCode ?? "Unknown"}</td>
                    <td>{session.Teacher?.Name ?? "Unknown"}</td>
                  </tr>";
            }

            if (string.IsNullOrEmpty(html))
            {
                html = "<tr><td colspan='5' class='text-center'>No schedules found for this week</td></tr>";
            }

            return Content(html, "text/html");
        }
        catch (Exception ex)
        {
            return Content($"<tr><td colspan='5' class='text-danger'>Error loading schedule: {ex.Message}</td></tr>", "text/html");
        }
    }
}