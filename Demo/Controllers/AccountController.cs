using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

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

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    public IActionResult Login(UserLoginVM vm, string? returnURL)
    {
        if(ModelState.IsValid)
        { 
            if(!db.Users.Any(u => u.Id == vm.Id))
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

                // Set session variables
                HttpContext.Session.SetString("UserId", user.Id);
                HttpContext.Session.SetString("UserName", user.Name);
                HttpContext.Session.SetString("UserRole", role);

                // Redirect based on Role
                if (role == "Student")
                {
                    return RedirectToAction("Index", "Student");
                }
                else if (role == "Teacher")
                {
                    return RedirectToAction("Index", "Teacher");
                }
                else if (role == "Admin")
                {
                    return RedirectToAction("Index", "Admin");
                }
                return RedirectToAction("Index", "Home");  // fei fei de
            }
            else
            {
                ModelState.AddModelError("", "Invalid User ID or Password.");
            }
        }

        return View(vm);
    }

    public IActionResult SignUp()
    {
        return View();
    }

    [HttpPost]
    public IActionResult SignUp(UserVM vm)
    {
        if (ModelState.IsValid)
        {
            // Create the appropriate user type based on the selected role
            switch (vm.Role)
            {
                case "Student":
                    var student = new DB.Student
                    {
                        Id = vm.Id,
                        Name = vm.Name,
                        Email = vm.Email,
                        Hash = hp.HassPassword(vm.Password),
                        Phone = vm.Phone ?? "",
                        Gender = vm.Gender,
                        Status = "Active",
                        CourseId = 1, // Default course ID 
                        Group = "G1", // Default group 
                        EnrollmentDate = DateTime.Now
                    };
                    db.Students.Add(student);
                    break;

                case "Teacher":
                    var teacher = new DB.Teacher
                    {
                        Id = vm.Id,
                        Name = vm.Name,
                        Email = vm.Email,
                        Hash = hp.HassPassword(vm.Password),
                        Phone = vm.Phone ?? "",
                        Gender = vm.Gender,
                        Status = "Active"
                    };
                    db.Teachers.Add(teacher);
                    break;

                case "Admin":
                    var admin = new DB.Admin
                    {
                        Id = vm.Id,
                        Name = vm.Name,
                        Email = vm.Email,
                        Hash = hp.HassPassword(vm.Password),
                        Phone = vm.Phone ?? "",
                        Gender = vm.Gender,
                        Status = "Active"
                    };
                    db.Admins.Add(admin);
                    break;

                default:
                    ModelState.AddModelError("Role", "Please select a valid role");
                    return View(vm);
            }

            db.SaveChanges();
            TempData["Info"] = "Register successfully. Please login.";
            return RedirectToAction("Login");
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
        return View();
    }
}
