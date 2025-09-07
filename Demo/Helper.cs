using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using System.Net.Mail;
using System.Net;

namespace Demo;

public class Helper
{
    private readonly IHttpContextAccessor ct;
    private readonly IConfiguration cf;

    public Helper(IHttpContextAccessor ct, IConfiguration cf)
    {
        this.ct = ct;
        this.cf = cf;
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

    public string HassPassword(string password)
    {
        return ph.HashPassword(0, password);
    }

    public bool VerifyPassword(string hash, string password)
    {
        return ph.VerifyHashedPassword(0, hash, password)
               == PasswordVerificationResult.Success;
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
}