using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Text.RegularExpressions;
using static System.Net.Mime.MediaTypeNames;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;



namespace Demo;

public class Helper
{
    private readonly IHttpContextAccessor ct;
    private readonly IConfiguration cf;
    private readonly DB db;

    public Helper(IHttpContextAccessor ct, IConfiguration cf, DB db)
    {
        this.ct = ct;
        this.cf = cf;
        this.db = db;
    }

    public void SignIn(string id, string name, string role, bool rememberMe)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, id),
            new(ClaimTypes.Name, name),
            new(ClaimTypes.Role, role),
        ];

        ClaimsIdentity identity = new(claims, "Cookies");

        ClaimsPrincipal principal = new(identity);

        AuthenticationProperties properties = new()
        {
            ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(14) : DateTimeOffset.UtcNow.AddHours(2),
            IsPersistent = rememberMe,
        };

        ct.HttpContext!.SignInAsync(principal, properties);
    }

    public void SignOut()
    {
        ct.HttpContext!.SignOutAsync();
    }

    private PasswordHasher<object> ph = new();

    public string HashPassword(string password)
    {
        return ph.HashPassword(0, password);
    }

    public bool VerifyPassword(string hash, string password)
    {
        return ph.VerifyHashedPassword(0, hash, password)
               == PasswordVerificationResult.Success;
    }

    // Generate a random 10-character password with uppercase, lowercase letters and digits(new)
    public string RandomPassword()
    {
        string s = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
        string password = "";

        Random r = new();

        for (int i = 1; i <= 10; i++)
        {
            password += s[r.Next(s.Length)];
        }

        return password;
    }

    // ------------------------------------------------------------------------
    // Photo Upload
    // ------------------------------------------------------------------------

    public string ValidatePhoto(IFormFile f)
    {
        var reType = new Regex(@"^image\/(jpeg|png)$", RegexOptions.IgnoreCase);
        var reName = new Regex(@"^.+\.(jpeg|jpg|png)$", RegexOptions.IgnoreCase);

        if (!reType.IsMatch(f.ContentType) || !reName.IsMatch(f.FileName))
        {
            return "Only JPG and PNG photo is allowed.";
        }
        else if (f.Length > 1 * 1024 * 1024)
        {
            return "Photo size cannot more than 1MB.";
        }

        return "";
    }

    public string SavePhoto(IFormFile f, string folder, IWebHostEnvironment en, string userId)
    {
        // Use userId as the filename instead of a random GUID
        string filename = $"{userId}.jpg";
        string targetFolder = Path.Combine(en.WebRootPath, folder);
        string path = Path.Combine(targetFolder, filename);

        // Ensure directory exists
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var options = new ResizeOptions
        {
            Size = new Size(200, 200),
            Mode = ResizeMode.Crop,
            Position = AnchorPositionMode.Center
        };

        using var stream = f.OpenReadStream();
        using var image = SixLabors.ImageSharp.Image.Load(stream);
        image.Mutate(x => x.Resize(options));
        image.Save(path);

        return filename;
    }

    public string SavePhotoFromBase64(string base64Image, string folderName, IWebHostEnvironment env)
    {
        // Remove data URI prefix if present
        var base64 = Regex.Replace(base64Image, @"^data:image\/[a-zA-Z]+;base64,", "");
        byte[] imageBytes = Convert.FromBase64String(base64);
        string fileName = Guid.NewGuid().ToString() + ".png";  // Save with a unique filename
        string savePath = Path.Combine(env.WebRootPath, folderName);

        if (!Directory.Exists(savePath)) Directory.CreateDirectory(savePath);

        string filePath = Path.Combine(savePath, fileName);
        System.IO.File.WriteAllBytes(filePath, imageBytes);

        return fileName;
    }

    public void DeletePhoto(string file, string folder, IWebHostEnvironment en)
    {
        try
        {
            file = Path.GetFileName(file);
            var path = Path.Combine(en.WebRootPath, folder, file);

            if (File.Exists(path))
            {
                File.Delete(path);
                Console.WriteLine($"Deleted file: {path}");
            }
            else
            {
                Console.WriteLine($"File not found, cannot delete: {path}");
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine($"Error deleting file: {ex.Message}");
            throw new Exception("The application does not have permission to delete the file. Please check folder permissions.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Unexpected error deleting file: {ex.Message}");
            throw;
        }
    }

    // Universal method for getting timetable data across all roles
    public List<ClassScheduleVM> GetTimetableData(string role, string id, DateTime startDate, DateTime endDate)
    {
        // Convert to DateOnly for database comparison
        DateOnly weekStartDateOnly = DateOnly.FromDateTime(startDate);
        DateOnly weekEndDateOnly = DateOnly.FromDateTime(endDate);
        
        // Create result list
        List<ClassScheduleVM> scheduleVMs = new();

        try
        {
            // Based on role, get the appropriate schedules
            switch (role.ToLower())
            {
                case "admin":
                    if (int.TryParse(id, out int classroomId))
                    {
                        scheduleVMs = GetClassroomSchedules(classroomId, weekStartDateOnly, weekEndDateOnly, startDate, endDate);
                    }
                    break;

                case "teacher":
                    scheduleVMs = GetTeacherSchedules(id, weekStartDateOnly, weekEndDateOnly, startDate, endDate);
                    break;

                case "student":
                    scheduleVMs = GetStudentSchedules(id, weekStartDateOnly, weekEndDateOnly, startDate, endDate);
                    break;
            }

            // Sort results by day of week and time
            scheduleVMs = scheduleVMs
                .OrderBy(s => (int)s.DayOfWeek)
                .ThenBy(s => s.StartTime)
                .ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting timetable: {ex.Message}");
        }

        return scheduleVMs;
    }
    
    // Helper method for classroom schedules (Admin view)
    private List<ClassScheduleVM> GetClassroomSchedules(int classroomId, DateOnly weekStartDateOnly, DateOnly weekEndDateOnly, 
        DateTime startDate, DateTime endDate)
    {
        var scheduleVMs = new List<ClassScheduleVM>();

        // 1. Get active sessions for this classroom in the specified week
        var weeklySessions = db.ClassSessions
            .Where(cs => cs.ClassroomId == classroomId &&
                        cs.SessionDate >= weekStartDateOnly &&
                        cs.SessionDate <= weekEndDateOnly &&
                        !cs.IsCancelled)
            .Include(cs => cs.ClassSchedule)
            .ThenInclude(cs => cs.Term)
            .Include(cs => cs.Subject)
            .Include(cs => cs.Teacher)
            .Include(cs => cs.Classroom)
            .ToList();

        // Add sessions to result
        foreach (var session in weeklySessions)
        {
            if (session.ClassSchedule != null && session.Subject != null && session.Teacher != null)
            {
                var dayOfWeek = session.SessionDate.DayOfWeek;
                bool isSpecial = session.ClassSchedule.Status == "Special";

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

        // 2. Get regular schedules that apply to this week
        var regularSchedules = db.ClassSchedules
            .Where(cs => cs.ClassroomId == classroomId &&
                        cs.Status == "Active" &&
                        cs.Term.StartDate <= weekEndDateOnly &&
                        cs.Term.EndDate >= weekStartDateOnly)
            .Include(cs => cs.Subject)
            .Include(cs => cs.Teacher)
            .Include(cs => cs.Classroom)
            .Include(cs => cs.Term)
            .ToList();

        // Add regular schedules that don't have existing sessions
        foreach (var schedule in regularSchedules)
        {
            AddRegularScheduleIfNeeded(scheduleVMs, schedule, startDate, endDate);
        }

        return scheduleVMs;
    }

    // Helper method for teacher schedules
    private List<ClassScheduleVM> GetTeacherSchedules(string teacherId, DateOnly weekStartDateOnly, DateOnly weekEndDateOnly,
        DateTime startDate, DateTime endDate)
    {
        var scheduleVMs = new List<ClassScheduleVM>();

        // 1. Get active sessions for this teacher in the specified week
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

        // Add sessions to result
        foreach (var session in weeklySessions)
        {
            if (session.ClassSchedule != null && session.Subject != null)
            {
                var dayOfWeek = session.SessionDate.DayOfWeek;
                bool isSpecial = session.ClassSchedule.Status == "Special";

                scheduleVMs.Add(new ClassScheduleVM
                {
                    Id = session.Id,
                    DayOfWeek = dayOfWeek,
                    StartTime = session.ClassSchedule.StartTime,
                    EndTime = session.ClassSchedule.EndTime,
                    SubjectName = session.Subject.Name ?? "Unknown Subject",
                    TeacherName = "You", // Special case for teachers
                    TermName = session.ClassSchedule.Term?.Name ?? "Unknown Term",
                    ClassroomGradeCode = session.Classroom?.GradeCode ?? "Unknown Grade",
                    Status = isSpecial ? "SpecialSession" : "Active"
                });
            }
        }

        // 2. Get regular schedules that apply to this week
        var regularSchedules = db.ClassSchedules
            .Where(cs => cs.TeacherId == teacherId &&
                        cs.Status == "Active" &&
                        cs.Term.StartDate <= weekEndDateOnly &&
                        cs.Term.EndDate >= weekStartDateOnly)
            .Include(cs => cs.Subject)
            .Include(cs => cs.Classroom)
            .Include(cs => cs.Term)
            .ToList();

        // Add regular schedules that don't have existing sessions
        foreach (var schedule in regularSchedules)
        {
            AddRegularScheduleIfNeeded(scheduleVMs, schedule, startDate, endDate, "You");
        }

        return scheduleVMs;
    }

    // Helper method for student schedules
    private List<ClassScheduleVM> GetStudentSchedules(string studentId, DateOnly weekStartDateOnly, DateOnly weekEndDateOnly,
        DateTime startDate, DateTime endDate)
    {
        var scheduleVMs = new List<ClassScheduleVM>();

        // Get all classrooms the student is enrolled in
        var classrooms = db.ClassroomStudents
            .Where(cs => cs.StudentId == studentId)
            .Select(cs => cs.ClassroomId)
            .ToList();

        if (!classrooms.Any())
            return scheduleVMs;

        // 1. Get active sessions for student's classrooms in the specified week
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

        // Add sessions to result
        foreach (var session in weeklySessions)
        {
            if (session.ClassSchedule != null && session.Subject != null && session.Teacher != null)
            {
                var dayOfWeek = session.SessionDate.DayOfWeek;
                bool isSpecial = session.ClassSchedule.Status == "Special";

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

        // 2. Get regular schedules that apply to this week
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

        // Add regular schedules that don't have existing sessions
        foreach (var schedule in regularSchedules)
        {
            AddRegularScheduleIfNeeded(scheduleVMs, schedule, startDate, endDate);
        }

        return scheduleVMs;
    }

    // Helper method to add regular schedules if needed
    private void AddRegularScheduleIfNeeded(List<ClassScheduleVM> scheduleVMs, ClassSchedule schedule, 
        DateTime startDate, DateTime endDate, string customTeacherName = null)
    {
        // Find the day of this week that matches schedule's day of week
        var sessionDate = startDate;
        while (sessionDate.DayOfWeek != schedule.DayOfWeek && sessionDate <= endDate)
        {
            sessionDate = sessionDate.AddDays(1);
        }

        // Skip if no matching day found
        if (sessionDate > endDate)
            return;

        // Convert to DateOnly for comparison
        var sessionDateOnly = DateOnly.FromDateTime(sessionDate);

        // Check if date is within term dates
        if (sessionDateOnly < schedule.Term.StartDate || sessionDateOnly > schedule.Term.EndDate)
            return;

        // Check if session already exists
        var existingSession = db.ClassSessions.FirstOrDefault(ws =>
            ws.SessionDate == sessionDateOnly &&
            ws.ClassScheduleId == schedule.Id);

        // Skip if session exists and is not cancelled (already included) or is cancelled (should not show)
        if (existingSession != null)
            return;

        // Add regular schedule if no existing session
        if (schedule.Subject != null && schedule.Teacher != null)
        {
            scheduleVMs.Add(new ClassScheduleVM
            {
                Id = schedule.Id,
                DayOfWeek = schedule.DayOfWeek,
                StartTime = schedule.StartTime,
                EndTime = schedule.EndTime,
                SubjectName = schedule.Subject.Name ?? "Unknown Subject",
                TeacherName = customTeacherName ?? (schedule.Teacher?.Name ?? "Unknown Teacher"),
                TermName = schedule.Term?.Name ?? "Unknown Term",
                ClassroomGradeCode = schedule.Classroom?.GradeCode ?? "Unknown Grade",
                Status = "Scheduled" // This is from the schedule, not an actual session
            });
        }
    }

    // Helper method to get week start and end dates
    public (DateTime startDate, DateTime endDate) GetWeekRange(string weekStartDateStr = null)
    {
        if (!DateTime.TryParse(weekStartDateStr, out DateTime startDate))
        {
            // Default to current week's Sunday if invalid date
            startDate = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
        }
        
        DateTime endDate = startDate.AddDays(6); // Saturday
        return (startDate, endDate);
    }

    public void SendEmail(MailMessage mail)
    {
        string user = cf["Smtp:User"] ?? "";
        string pass = cf["Smtp:Pass"] ?? "";
        string name = cf["Smtp:Name"] ?? "";
        string host = cf["Smtp:Host"] ?? "";
        int port = cf.GetValue<int>("Smtp:Port");

        mail.From = new MailAddress(user, name);

        using var smtp = new SmtpClient
        {
            Host = host,
            Port = port,
            EnableSsl = true,
            Credentials = new NetworkCredential(user, pass),
        };

        smtp.Send(mail);
    }

    public void SendLateAttendanceEmail(string studentEmail, string studentName, string className, string subjectName, DateOnly sessionDate, string teacherName)
    {
        var mail = new MailMessage();
        mail.To.Add(new MailAddress(studentEmail, studentName));
        mail.Subject = $"Attendance Notice: Late for {subjectName} class";

        // Create HTML body
        string body = $@"
        <html>
        <head>
            <style>
                body {{
                    font-family: Arial, sans-serif;
                    line-height: 1.6;
                    color: #333;
                }}
                .container {{
                    max-width: 600px;
                    margin: 0 auto;
                    padding: 20px;
                    border: 1px solid #ddd;
                    border-radius: 5px;
                }}
                .header {{
                    background-color: #f8f9fa;
                    padding: 10px;
                    border-radius: 5px;
                    margin-bottom: 20px;
                    border-left: 4px solid #dc3545;
                }}
                .warning {{
                    color: #dc3545;
                    font-weight: bold;
                }}
                .details {{
                    background-color: #f8f9fa;
                    padding: 15px;
                    border-radius: 5px;
                    margin: 20px 0;
                }}
                .footer {{
                    font-size: 12px;
                    text-align: center;
                    margin-top: 30px;
                    color: #6c757d;
                }}
            </style>
        </head>
        <body>
            <div class='container'>
                <div class='header'>
                    <h2>Attendance Notice</h2>
                </div>
                <p>Dear {studentName},</p>
                <p>This is an automated notification to inform you that you were marked as <span class='warning'>late</span> for today's class:</p>
                
                <div class='details'>
                    <p><strong>Subject:</strong> {subjectName}</p>
                    <p><strong>Class:</strong> {className}</p>
                    <p><strong>Date:</strong> {sessionDate.ToString("dddd, MMMM d, yyyy")}</p>
                    <p><strong>Teacher:</strong> {teacherName}</p>
                </div>
                
                <p>Regular attendance and punctuality are important for your academic success. If you believe this is an error, please contact your teacher or the school administration.</p>
                
                <p>Thank you for your attention to this matter.</p>
                
                <p>Best regards,<br>School Administration</p>
                
                <div class='footer'>
                    <p>This is an automated message. Please do not reply to this email.</p>
                </div>
            </div>
        </body>
        </html>
        ";

        mail.Body = body;
        mail.IsBodyHtml = true;

        SendEmail(mail);
    }

    ////// Add this method to validate attendance codes
    //public bool IsValidAttendanceCode(int sessionId, string code, out ClassSession session)
    //{
    //    session = db.ClassSessions
    //        .Include(cs => cs.ClassSchedule)
    //        .Include(cs => cs.Classroom)
    //        .Include(cs => cs.Subject)
    //        .FirstOrDefault(cs => cs.Id == sessionId && cs.AttendanceCode == code);

    //    if (session == null)
    //        return false;

    //    // Check if the session is active (today and within time range)
    //    var now = DateTime.Now;
    //    var sessionDate = session.SessionDate;
    //    var today = DateOnly.FromDateTime(now);

    //    bool isSessionToday = sessionDate == today;
    //    bool isSessionActive = isSessionToday &&
    //                         now.TimeOfDay >= session.ClassSchedule.StartTime &&
    //                         now.TimeOfDay <= session.ClassSchedule.EndTime;

    //    return isSessionActive;
    //}

    // Add to the Helper class
    public string GeneratePasswordResetToken()
    {
        // Generate a secure random token (using GUID + timestamp for uniqueness)
        return Guid.NewGuid().ToString("N") + "-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    public void SendPasswordResetEmail(string email, string name, string resetLink)
    {
        var mail = new MailMessage();
        mail.To.Add(new MailAddress(email, name));
        mail.Subject = "Password Reset Request";

        string body = $@"
        <html>
        <head>
            <style>
                body {{
                    font-family: Arial, sans-serif;
                    line-height: 1.6;
                    color: #333;
                }}
                .container {{
                    max-width: 600px;
                    margin: 0 auto;
                    padding: 20px;
                    border: 1px solid #ddd;
                    border-radius: 5px;
                }}
                .header {{
                    background-color: #f8f9fa;
                    padding: 10px;
                    border-radius: 5px;
                    margin-bottom: 20px;
                    border-left: 4px solid #007bff;
                }}
                .button {{
                    display: inline-block;
                    padding: 10px 20px;
                    background-color: #007bff;
                    color: white;
                    text-decoration: none;
                    border-radius: 5px;
                    margin: 15px 0;
                }}
                .footer {{
                    font-size: 12px;
                    text-align: center;
                    margin-top: 30px;
                    color: #6c757d;
                }}
                .note {{
                    padding: 10px 15px;
                    border-radius: 5px;
                    background-color: #f8f9fa;
                    border-left: 4px solid #6c757d;
                    margin: 15px 0;
                }}
            </style>
        </head>
        <body>
            <div class='container'>
                <div class='header'>
                    <h2>Password Reset Request</h2>
                </div>
                <p>Dear {name},</p>
                <p>We received a request to reset your password. Click the button below to create a new password:</p>
                
                <div style='text-align: center;'>
                    <a href='{resetLink}' class='button'>Reset Your Password</a>
                </div>
                
                <div class='note'>
                    <p>This link will expire in 15 minutes. If you did not request a password reset, please ignore this email.</p>
                </div>
                
                <p>Thank you,<br>School Administration</p>
                
                <div class='footer'>
                    <p>This is an automated message. Please do not reply to this email.</p>
                </div>
            </div>
        </body>
        </html>";

        mail.Body = body;
        mail.IsBodyHtml = true;

        SendEmail(mail);
    }

    public void SendPasswordResetConfirmationEmail(string email, string name)
    {
        var mail = new MailMessage();
        mail.To.Add(new MailAddress(email, name));
        mail.Subject = "Your Password Has Been Reset";

        string body = $@"
        <html>
        <head>
            <style>
                body {{
                    font-family: Arial, sans-serif;
                    line-height: 1.6;
                    color: #333;
                }}
                .container {{
                    max-width: 600px;
                    margin: 0 auto;
                    padding: 20px;
                    border: 1px solid #ddd;
                    border-radius: 5px;
                }}
                .header {{
                    background-color: #f8f9fa;
                    padding: 10px;
                    border-radius: 5px;
                    margin-bottom: 20px;
                    border-left: 4px solid #28a745;
                }}
                .alert {{
                    padding: 10px 15px;
                    border-radius: 5px;
                    background-color: #f8f9fa;
                    border-left: 4px solid #dc3545;
                    margin: 15px 0;
                }}
                .footer {{
                    font-size: 12px;
                    text-align: center;
                    margin-top: 30px;
                    color: #6c757d;
                }}
            </style>
        </head>
        <body>
            <div class='container'>
                <div class='header'>
                    <h2>Password Reset Successful</h2>
                </div>
                <p>Dear {name},</p>
                <p>Your password has been successfully reset.</p>
                <p>You can now log in with your new password.</p>
                
                <div class='alert'>
                    <p><strong>Important:</strong> If you did not initiate this password reset, please contact our support team immediately as your account security may have been compromised.</p>
                </div>
                
                <p>Thank you,<br>School Administration</p>
                
                <div class='footer'>
                    <p>This is an automated message. Please do not reply to this email.</p>
                </div>
            </div>
        </body>
        </html>";

        mail.Body = body;
        mail.IsBodyHtml = true;

        SendEmail(mail);
    }

    public void SendDonationThankYouEmail(string email, string name, decimal amount)
    {
        var mail = new MailMessage();
        mail.To.Add(new MailAddress(email, name));
        mail.Subject = "Thank You for Your Generous Donation";

        string body = $@"
    <html>
    <head>
        <style>
            body {{
                font-family: Arial, sans-serif;
                line-height: 1.6;
                color: #333;
            }}
            .container {{
                max-width: 600px;
                margin: 0 auto;
                padding: 20px;
                border: 1px solid #ddd;
                border-radius: 5px;
            }}
            .header {{
                background-color: #f8f9fa;
                padding: 15px;
                border-radius: 5px;
                margin-bottom: 20px;
                border-left: 4px solid #28a745;
                text-align: center;
            }}
            .amount-highlight {{
                background-color: #e8f5e8;
                padding: 15px;
                border-radius: 5px;
                text-align: center;
                margin: 20px 0;
                border-left: 4px solid #28a745;
            }}
            .footer {{
                font-size: 12px;
                text-align: center;
                margin-top: 30px;
                color: #6c757d;
                border-top: 1px solid #eee;
                padding-top: 20px;
            }}
            .thank-you {{
                color: #28a745;
                font-size: 24px;
                font-weight: bold;
                margin: 0;
            }}
        </style>
    </head>
    <body>
        <div class='container'>
            <div class='header'>
                <h2 class='thank-you'>Thank You for Your Donation!</h2>
            </div>
            
            <p>Dear {name},</p>
            
            <p>We are incredibly grateful for your generous donation to our school. Your support makes a real difference in the lives of our students and helps us continue providing quality education.</p>
            
            <div class='amount-highlight'>
                <h3 style='margin: 0; color: #28a745;'>Donation Amount: RM {amount:F2}</h3>
                <p style='margin: 5px 0 0 0; font-size: 14px;'>Payment processed successfully</p>
            </div>
            
            <p>Your contribution will help us:</p>
            <ul>
                <li>Improve educational facilities and resources</li>
                <li>Support student programs and activities</li>
                <li>Enhance learning opportunities for all students</li>
                <li>Maintain and upgrade school infrastructure</li>
            </ul>
                        
            <p>Once again, thank you for your kindness and support. Together, we are building a brighter future for our students.</p>
            
            <p>With sincere appreciation,<br>
            <strong>School Administration Team</strong></p>
            
            <div class='footer'>
                <p>This is an automated confirmation email for your donation.</p>
                <p>If you have any questions, please contact us at blablabla.gmail.com</p>
                <p>&copy; 2024 YamCha All rights reserved.</p>
            </div>
        </div>
    </body>
    </html>";

        mail.Body = body;
        mail.IsBodyHtml = true;
        SendEmail(mail);
    }
}