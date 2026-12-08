using Microsoft.AspNetCore.Mvc;

namespace TruCastAdmin.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Stream()
        {
            return View();
        }
        public IActionResult Podcast()
        {
            return View();
        }

        public IActionResult MarketPlace()
        {
            return View();
        }
    }
}
