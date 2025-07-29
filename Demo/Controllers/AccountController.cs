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

    //public IActionResult Login()
    //{
    //    return View();
    //}

    //public bool CheckId(string id)
    //{
    //    // No existing product with the given id
    //    return db.Users.Any(u => u.Id == vm.Id);
    //}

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
                // Sign in using helper 
                hp.SignIn(user.Id, user.Name, user.Role,  vm.RememberMe);

                // Set session or cookie for logged-in user
                HttpContext.Session.SetString("UserId", user.Id);

                //Reedirect based on Role

                if (user.Role == "Student")
                {
                    return RedirectToAction("Index", "Student");
                }
                else if (user.Role == "Teacher")
                {
                    return RedirectToAction("Index", "Teacher");
                }
                else if (user.Role == "Admin")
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
        // Log validation state
        foreach (var state in ModelState)
        {
            if (state.Value.Errors.Count > 0)
            {
                Console.WriteLine($"Error in {state.Key}: {string.Join(", ", state.Value.Errors.Select(e => e.ErrorMessage))}");
            }
        }

        if (ModelState.IsValid)
        {
            db.Users.Add(new()
            {
                Id = vm.Id,
                Name = vm.Name,
                Email = vm.Email,
                Hash = hp.HassPassword(vm.Password), // Hash the password
                Phone = vm.Phone ?? "",
                Gender = vm.Gender,
                Status = "Active",
                //Role = vm.Role
            });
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
