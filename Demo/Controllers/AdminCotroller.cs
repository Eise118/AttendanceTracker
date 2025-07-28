using Microsoft.AspNetCore.Mvc;

namespace Demo.Controllers
{
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
