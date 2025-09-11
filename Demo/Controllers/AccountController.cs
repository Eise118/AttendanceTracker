using Demo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;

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
    public IActionResult QRLogin()
    {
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
}