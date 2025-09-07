using System.Net;
using System.Net.Mail;

namespace Demo.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true)
        {
            try
            {
                var smtpSettings = _configuration.GetSection("SmtpSettings");
                var host = smtpSettings["Host"];
                var port = int.Parse(smtpSettings["Port"]);
                var username = smtpSettings["Username"];
                var password = smtpSettings["Password"];
                var enableSsl = bool.Parse(smtpSettings["EnableSsl"]);
                var fromEmail = smtpSettings["FromEmail"];
                var fromName = smtpSettings["FromName"];

                using var client = new SmtpClient(host, port)
                {
                    Credentials = new NetworkCredential(username, password),
                    EnableSsl = enableSsl
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, fromName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = isHtml
                };

                mailMessage.To.Add(toEmail);
                await client.SendMailAsync(mailMessage);
                _logger.LogInformation($"Email sent to {toEmail} successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send email: {ex.Message}");
                throw;
            }
        }

        public async Task SendLateNotificationAsync(string studentName, string studentEmail, string className, string subjectName, DateOnly sessionDate, string teacherName)
        {
            var subject = $"Attendance Notice: Late for {subjectName} class";
            var body = $@"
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

            await SendEmailAsync(studentEmail, subject, body);
        }
    }
}