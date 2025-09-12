using Demo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using System.Net;
using System.Net.Mail;

namespace Demo.Controllers;


public class AccountController : Controller
{
    private readonly DB db;
    private readonly Helper hp;
    private readonly IWebHostEnvironment env;

    public AccountController(DB db, Helper hp, IWebHostEnvironment env)
    {
        this.db = db;
        this.hp = hp;
        this.env = env;
    }

    public IActionResult CheckUserId(string id)
    {
        bool available = !db.Users.Any(u => u.Id == id);
        return Json(available);
    }

    public IActionResult CheckUserEmail(string email)
    {
        // Only check for duplicate emails in Teachers and Admins, not Students
        bool available = !db.Users.Any(u => u.Email == email && (u.Role == "Teacher" || u.Role == "Admin"));
        return Json(available);
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl, string? message)
    {
        ViewBag.ReturnUrl = returnUrl;

        if (!string.IsNullOrEmpty(message))
        {
            ViewBag.ErrorMessage = message;
        }

        return View();
    }

    ////[Authorize(Roles = "Admin")]
    //public IActionResult SignUpAdmin()
    //{
    //    // Check if the GenerateUserId method exists in this controller
    //    // If not, you'll need to implement it or call it from another service
    //    var model = new AdminSignUpVM
    //    {
    //        Id = GenerateUserIdForAdmin(), // You'll need to implement this
    //        Role = "Admin"
    //    };
    //    return View(model);
    //}

    //[HttpPost]
    ////[Authorize(Roles = "Admin")]
    //public IActionResult SignUpAdmin(AdminSignUpVM vm)
    //{
    //    if (ModelState.IsValid)
    //    {
    //        try
    //        {
    //            var admin = new Admin
    //            {
    //                Id = vm.Id,
    //                Name = vm.Name,
    //                Email = vm.Email,
    //                Hash = hp.HassPassword(vm.Password),
    //                Age = vm.Age,
    //                Phone = vm.Phone ?? "",
    //                Gender = vm.Gender,
    //                Role = "Admin",
    //                Status = "Active"
    //            };
    //            db.Admins.Add(admin);
    //            db.SaveChanges();
    //            TempData["Info"] = "Admin registered successfully. Please login.";
    //            return RedirectToAction("Index");
    //        }
    //        catch (Exception ex)
    //        {
    //            Console.WriteLine($"Error saving admin: {ex.Message}");
    //            if (ex.InnerException != null)
    //            {
    //                Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
    //            }

    //            ModelState.AddModelError("", $"Error registering admin: {ex.Message}");
    //        }
    //    }

    //    return View(vm);
    //}

    [HttpPost]
    public IActionResult Login(UserLoginVM vm, string? returnURL)
    {
        if (ModelState.IsValid)
        {
            if (!db.Users.Any(u => u.Id == vm.Id))
            {
                ModelState.AddModelError("Id", "ID not found. Please ensure you in this institution");
                return View(vm);
            }

            // Get t user from the database
            var user = db.Users.FirstOrDefault(u => u.Id == vm.Id);

            if (user != null && hp.VerifyPassword(user.Hash, vm.Password))
            {
                string role = user.Role;

                // Debug the role
                Console.WriteLine($"User role sign in is {role}");

                hp.SignIn(user.Id, user.Name, role, vm.RememberMe);


                // Redirect based on Role
                if (role == "Student")
                {
                    return RedirectToAction("ViewAttendance", "Student");
                }
                else if (role == "Teacher")
                {
                    return RedirectToAction("ViewSchedule", "Teacher");
                }
                else if (role == "Admin")
                {
                    return RedirectToAction("ViewClasses", "Admin");
                }
            }
            else
            {
                ModelState.AddModelError("", "Invalid User ID or Password.");
            }
        }

        return View(vm);
    }



    public IActionResult Logout()
    {
        hp.SignOut();
        return RedirectToAction("Login", "Account");
    }

    public IActionResult AccessDenied()
    {
        // Instead of redirecting to login, show a dedicated access denied page
        ViewBag.ErrorMessage = "You don't have permission to access this resource.";
        return View("AccessDenied");
    }

    private string GenerateUserIdForAdmin()
    {
        // Get current year last two digits
        string yearPrefix = DateTime.Now.Year.ToString().Substring(2);
        string rolePrefix = "ADM";

        // Get the highest existing sequence number for this year and role
        string pattern = $"{yearPrefix}{rolePrefix}";
        int lastSequenceNumber = 0;

        var lastAdmin = db.Admins
            .Where(u => u.Id.StartsWith(pattern))
            .OrderByDescending(u => u.Id)
            .FirstOrDefault();

        if (lastAdmin != null)
        {
            string sequencePart = lastAdmin.Id.Substring(pattern.Length);
            int.TryParse(sequencePart, out lastSequenceNumber);
        }

        // Increment the sequence number
        int newSequenceNumber = lastSequenceNumber + 1;

        // Format the sequence number with leading zeros (5 digits)
        string sequenceNumberFormatted = newSequenceNumber.ToString("D5");

        // Combine all parts to create the ID
        return $"{yearPrefix}{rolePrefix}{sequenceNumberFormatted}";
    }

    // GET: Account/QRLogin
    [AllowAnonymous]
    public IActionResult QRLogin(int? sessionId = null, string code = null)
    {
        // Store the session ID and code in TempData for post-login redirect
        if (sessionId.HasValue && !string.IsNullOrEmpty(code))
        {
            TempData["QRSessionId"] = sessionId.Value;
            TempData["QRCode"] = code;
        }

        // If already logged in as student, redirect to process attendance
        if (User.Identity.IsAuthenticated && User.IsInRole("Student"))
        {
            return RedirectToAction("ProcessQRAttendance", "Student");
        }
        return View();
    }

    // POST: Account/QRLogin
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public IActionResult QRLogin(UserLoginVM vm)
    {
        if (ModelState.IsValid)
        {
            var user = db.Students.FirstOrDefault(u => u.Id == vm.Id && u.Status == "Active");

            if (user != null && hp.VerifyPassword(user.Hash, vm.Password))
            {
                // Sign in the user
                hp.SignIn(user.Id, user.Name, "Student", vm.RememberMe);

                // Redirect to process attendance
                return RedirectToAction("ProcessQRAttendance", "Student");
            }

            ViewBag.ErrorMessage = "Invalid ID or password.";
        }

        return View(vm);
    }

    // GET: Account/UpdatePassword(new)
    [Authorize]
    public IActionResult UpdatePassword()
    {
        return View();
    }

    // GET: Account/ResetPassword(new)
    public IActionResult ResetPassword()
    {
        return View();
    }

    // POST: Account/ResetPassword
    [HttpPost]
    public IActionResult ResetPassword(ResetPasswordVM vm)
    {
        // Validate incoming model first
        if (!ModelState.IsValid)
            return View(vm);

        // Find user by email (Email is not the PK so don't use Find)
        var u = db.Users.FirstOrDefault(x => x.Email == vm.Email);
        if (u == null)
        {
            // Attach error to the Email field so it's shown next to the input
            ModelState.AddModelError("Email", "Email not found.");
            return View(vm);
        }

        // Generate and save new password
        string password = hp.RandomPassword();
        u.Hash = hp.HashPassword(password);
        db.SaveChanges();

        // TODO: send reset password email to u.Email

        TempData["Info"] = $"Password reset to <b>{password}</b>.";
        return RedirectToAction("Login", "Account");
    }

    // GET: Account/ForgotPassword(new)
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    // POST: Account/ForgotPassword
    [HttpPost]
    public IActionResult ForgotPassword(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            ViewBag.ErrorMessage = "Please enter your User ID.";
            return View();
        }

        var user = db.Users.FirstOrDefault(x => x.Id == id);
        if (user == null)
        {
            ViewBag.ErrorMessage = "User ID not found.";
            return View();
        }

        // Generate and save new password
        string newPassword = hp.RandomPassword();
        user.Hash = hp.HashPassword(newPassword); // Make sure this uses the same logic as login
        db.SaveChanges();

        // TODO: send newPassword to user.Email via email provider

        TempData["Info"] = $"Password has been reset. New password: <b>{newPassword}</b>";
        return RedirectToAction("Login", "Account");
    }


    // GET: Account/ManageProfile
    [Authorize(Roles = "Student, Teacher, Admin")]
    public IActionResult ManageProfile()
    {
        // Prefer the NameIdentifier claim (PK = Id). Fallback to Email if claim not present.
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        User user = null;

        if (!string.IsNullOrEmpty(userId))
            user = db.Users.Find(userId);

        if (user == null)
        {
            var userEmail = User.Identity != null ? User.Identity.Name : null;
            if (userEmail != null)
                user = db.Users.FirstOrDefault(u => u.Email == userEmail);
        }

        if (!string.IsNullOrEmpty(userId))
        {
            user = db.Users.Find(userId);
            Console.WriteLine($"User found by ID: {(user != null ? "Yes" : "No")}");
        }

        if (user == null) return RedirectToAction("Login", "Account");

        // Create the base view model with common properties
        var vm = new UpdateProfileVM
        {
            Email = user.Email,
            Name = user.Name,
            PhotoURL = user.PhotoPath,
            Phone = user.Phone  // Add this line to populate the phone number
        };

        // Add role-specific properties
        if (User.IsInRole("Student"))
        {
            var student = db.Students.Find(userId);
            if (student != null)
            {
                vm.Grade = student.Grade;
                vm.ParentPhone = student.ParentPhone;
                vm.ParentEmail = student.ParentEmail;
            }
        }
        else if (User.IsInRole("Teacher"))
        {
            var teacher = db.Teachers.Find(userId);
            if (teacher != null)
            {
                vm.Department = teacher.Department;
                vm.Qualifications = teacher.Qualification;
            }
        }

        return View(vm);
    }

    // POST: Account/ManageProfile
    [HttpPost]
    [Authorize(Roles = "Student, Teacher, Admin")]
    public IActionResult ManageProfile(UpdateProfileVM vm)
    {
        try
        {
            // Validate the model and photo if provided
            if (vm.Photo != null)
            {
                string error = hp.ValidatePhoto(vm.Photo);
                if (!string.IsNullOrEmpty(error))
                {
                    ModelState.AddModelError("Photo", error);
                }
            }

            // Role-specific validation
            if (!string.IsNullOrEmpty(vm.Phone) && !System.Text.RegularExpressions.Regex.IsMatch(vm.Phone, @"^01\d{8}$"))
            {
                ModelState.AddModelError("Phone", "Invalid Phone Number. Format: 0123456789");
            }

            // Get user by Id from claims
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var user = db.Users.Find(userId);

            if (user == null)
            {
                TempData["Error"] = "User not found. Please log in again.";
                return RedirectToAction("Login");
            }

            // For debugging, log the before and after values
            Console.WriteLine($"Before update - Phone: {user.Phone}");

            // Update common properties
            user.Name = vm.Name;
            user.Phone = vm.Phone; // Update the phone for User entity
            
            // Process photo if provided...

            // Update role-specific properties
            if (User.IsInRole("Student"))
            {
                var student = db.Students.Find(userId);
                if (student != null)
                {
                    student.Phone = vm.Phone; // Update phone in Student entity
                    // Other student properties...
                }
            }
            else if (User.IsInRole("Teacher"))
            {
                var teacher = db.Teachers.Find(userId);
                if (teacher != null)
                {
                    teacher.Phone = vm.Phone; // Update phone in Teacher entity
                    // Other teacher properties...
                }
            }
            else if (User.IsInRole("Admin"))
            {
                var admin = db.Admins.Find(userId);
                if (admin != null)
                {
                    admin.Phone = vm.Phone; // Update phone in Admin entity
                }
            }

            db.SaveChanges();

            Console.WriteLine($"After update - Phone: {user.Phone}");
            int rowsAffected = db.SaveChanges();
            Console.WriteLine($"Database update - Rows affected: {rowsAffected}");

            TempData["Success"] = "Profile updated successfully!";
            return RedirectToAction("ManageProfile");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception updating profile: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
            }
            
            TempData["Error"] = "An error occurred while updating your profile: " + ex.Message;
            return View(vm);
        }
    }

    // POST: Account/UpdatePassword
    [Authorize]
    [HttpPost]
    public IActionResult UpdatePassword(UpdateProfileVM vm)
    {
        // Get user by Id (not email) from claims
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var user = userId == null ? null : db.Users.Find(userId);
        if (user == null) return RedirectToAction("Login", "Account");

        // Validate minimum password length
        if (string.IsNullOrEmpty(vm.New) || vm.New.Length < 6)
        {
            ModelState.AddModelError("New", "Password must be at least 6 characters.");
        }
        
        // Validate password match
        if (vm.New != vm.Confirm)
        {
            ModelState.AddModelError("Confirm", "The new password and confirmation password do not match.");
        }
        
        // If current password not matched
        if (!hp.VerifyPassword(user.Hash, vm.Current))
        {
            ModelState.AddModelError("Current", "Current Password not matched.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                // Update user password (hash)
                user.Hash = hp.HashPassword(vm.New);
                db.SaveChanges();

                // Send password change notification email
                SendPasswordChangeEmail(user.Email, user.Name);

                TempData["Info"] = "Password updated successfully. Please log in again.";
                hp.SignOut();
                return RedirectToAction("Login", "Account");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "An error occurred while updating your password: " + ex.Message;
            }
        }

        return View(vm);
    }

    // Helper method to send password change notification
    private void SendPasswordChangeEmail(string email, string name)
    {
        try
        {
            var mail = new MailMessage();
            mail.To.Add(new MailAddress(email, name));
            mail.Subject = "Password Change Confirmation";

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
                    .alert {{
                        padding: 10px 15px;
                        border-radius: 5px;
                        background-color: #fff3cd;
                        border-left: 4px solid #ffc107;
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
                        <h2>Password Change Confirmation</h2>
                    </div>
                    <p>Dear {name},</p>
                    <p>Your account password has been successfully changed.</p>
                    <div class='alert'>
                        <p><strong>Important:</strong> If you did not initiate this password change, please contact our support team immediately as your account may have been compromised.</p>
                    </div>
                    <p>Thank you for helping keep your account secure.</p>
                    <p>Best regards,<br>School Administration</p>
                    <div class='footer'>
                        <p>This is an automated message. Please do not reply to this email.</p>
                    </div>
                </div>
            </body>
            </html>";

            mail.Body = body;
            mail.IsBodyHtml = true;

            hp.SendEmail(mail);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to send password change email: {ex.Message}");
            // Continue execution - email notification is not critical
        }
    }


    //[HttpGet]
    //[Authorize(Roles = "Student, Teacher, Admin")]
    //public IActionResult Profile()
    //{
    //    // Keep the existing UpdateProfile endpoint as the canonical handler.
    //    // A redirect preserves logic and authorization while making /Account/Profile work.
    //    return RedirectToAction(nameof(UpdateProfile));
    //}

}