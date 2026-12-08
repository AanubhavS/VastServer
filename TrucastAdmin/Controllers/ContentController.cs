using Microsoft.AspNetCore.Mvc;

namespace TruCastAdmin.Controllers
{
    //Created By Tufail
    public class ContentController : Controller
    {
        public IActionResult PrivacyPolicy()
        {
            return View();
        }

        public IActionResult TermsAndCondition()
        {
            return View();
        }

        public IActionResult AboutUs()
        {
            return View();
        }
    }
}
