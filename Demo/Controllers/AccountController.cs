using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Demo.Controllers
{
    public class AccountController : Controller
    {
        private readonly DB db;

        public AccountController(DB db)
        {
            this.db = db;
        }

        public IActionResult Index()
        {
            return View();
        }

        //public bool CheckId(string id)
        //{
        //    // No existing product with the given id
        //    return db.Users.Any(u => u.Id == vm.Id);
        //}

        public IActionResult Login(UserVM vm)
        {
            if(ModelState.IsValid("Id") && 
                !db.Users.Any(u => u.Id == vm.Id))
            {
                ModelState.AddModelError("Id", "ID not found. Please ensure you in this institution");
            }
            {
                // Check user credentials
                var user = db.Users.FirstOrDefault(u => u.Id == vm.Id && u.Password == vm.Password);
                if (user != null)
                {
                    // Set session or cookie for logged-in user
                    HttpContext.Session.SetString("UserId", user.Id);
                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    ModelState.AddModelError("", "Invalid User ID or Password.");
                }
            }

            return View();
        }
    }
}
