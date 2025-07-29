using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Demo.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly DB db;

        public StudentController(DB db)
        {
            this.db = db;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult ViewAttendance()
        {


            return View();
        }

        public IActionResult ViewClasses()
        {
            // Fetch courses for the student
            var studentId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(studentId))
            {
                return RedirectToAction("Login", "Account");
            }
            var courses = db.Courses.Where(c => c.Students.Any(s => s.Id == studentId)).ToList();
            return View(courses);
        }
    }
}
