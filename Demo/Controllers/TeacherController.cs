using Demo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;

namespace Demo.Controllers
{
    [Authorize(Roles = "Teacher")]
    public class TeacherController : Controller
    {
        private readonly DB db;

        // this dictionary will store temporary attendance codes for sessions in memory
        private static Dictionary<int, (string Code, DateTime Expiration)> _attendanceCodes = new();

        public TeacherController(DB db)
        {
            this.db = db;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult ViewSchedule()
        {
            // Get the current teacher's ID from claims
            var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(teacherId))
            {
                return RedirectToAction("Login", "Account");
            }

            // Get all active class schedules for this teacher
            var schedules = db.ClassSchedules
                .Include(cs => cs.Subject)
                .Include(cs => cs.Classroom)
                .Include(cs => cs.Term)
                .Where(cs => cs.TeacherId == teacherId && cs.Status == "Active")
                .Select(cs => new ClassScheduleVM
                {
                    Id = cs.Id,
                    DayOfWeek = cs.DayOfWeek,
                    StartTime = cs.StartTime,
                    EndTime = cs.EndTime,
                    SubjectName = cs.Subject.Name,
                    TeacherName = User.Identity.Name,
                    TermName = cs.Term.Name,
                    Status = cs.Status,
                    ClassroomGradeCode = cs.Classroom.GradeCode
                })
                .OrderBy(s => s.DayOfWeek)
                .ThenBy(s => s.StartTime)
                .ToList();

            // Get the teacher's information
            var teacher = db.Teachers.FirstOrDefault(t => t.Id == teacherId);

            ViewBag.TeacherName = teacher?.Name ?? User.Identity.Name;

            return View(schedules);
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
            int pageSize = 3; // Show 3 classes per page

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
            var upcomingAndCurrentSessions = allSessions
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
                .ToList(); // Remove the Take(5) here

            // Create the view model
            var viewModel = new TeacherClassSessionsVM
            {
                UpcomingAndCurrentSessions = upcomingAndCurrentSessions,
                CurrentDateTime = DateTime.Now
            };

            // Create a paged list from the view model
            var totalPages = (int)Math.Ceiling(upcomingAndCurrentSessions.Count / (double)pageSize);
            var pagedViewModel = new X.PagedList.StaticPagedList<TeacherClassSessionsVM>(
                new List<TeacherClassSessionsVM> { viewModel },
                pageNumber,
                pageSize,
                totalPages > 0 ? totalPages : 1
            );

            return View(pagedViewModel);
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
        public IActionResult UpdateAttendance(int sessionId, string studentId, string status, string? remarks)
        {
            // Get the current teacher's ID from claims
            var teacherId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(teacherId))
            {
                return Json(new { success = false, message = "Authentication required" });
            }

            // Verify the session belongs to this teacher
            var session = db.ClassSessions.FirstOrDefault(cs => cs.Id == sessionId && cs.TeacherId == teacherId);
            if (session == null)
            {
                return Json(new { success = false, message = "Session not found or access denied" });
            }

            try
            {
                // Find existing attendance record or create new one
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
                        Status = status,
                        Reason = remarks
                    };
                    db.AttendanceRecords.Add(attendanceRecord);
                }
                else
                {
                    // Update existing record
                    attendanceRecord.Status = status;
                    attendanceRecord.Reason = remarks;
                    attendanceRecord.Date = DateTime.Now;
                }

                db.SaveChanges();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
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

        // GET: Teacher/CheckAttendance
        public IActionResult CheckAttendance()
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

        // GET: Teacher/CheckAttendanceDetails/5
        public IActionResult CheckAttendanceDetails(int id)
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
                return RedirectToAction("CheckAttendance");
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
}
