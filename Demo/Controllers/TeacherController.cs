using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Demo.Models;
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

        // GET: Teacher/ManageAttendance
        public IActionResult UpcomingClasses()
        {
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

            // Check if each session has attendance records
            var sessionIds = allSessions.Select(s => s.Id).ToList();
            var sessionsWithAttendance = db.AttendanceRecords
                .Where(ar => sessionIds.Contains(ar.ClassSessionId))
                .GroupBy(ar => ar.ClassSessionId)
                .Select(g => new { SessionId = g.Key, Count = g.Count() })
                .ToDictionary(x => x.SessionId, x => x.Count);

            // Separate current/upcoming from past sessions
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
                .Take(3) 
                .ToList();

            var viewModel = new TeacherClassSessionsVM
            {
                UpcomingAndCurrentSessions = upcomingAndCurrentSessions,
                CurrentDateTime = DateTime.Now
            };

            return View(viewModel);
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
            var attendanceRecords = db.AttendanceRecords
                .Where(ar => ar.ClassSessionId == id)
                .ToDictionary(ar => ar.StudentId, ar => ar);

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
    }
}
