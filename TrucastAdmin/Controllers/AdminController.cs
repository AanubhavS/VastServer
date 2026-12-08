using Microsoft.AspNetCore.Mvc;

namespace TruCastAdmin.Controllers
{
    public class AdminController : Controller
    {
        public IActionResult Login()
        {
            return View();
        }
        public IActionResult ForgotPassword()
        {
            return View();
        }
        public IActionResult AddUser()
        {
            return View();
        }
        public IActionResult ResetPassword()
        {
            return View();
        }

        public IActionResult VerifyOTP()
        {
            return View();
        }
        public IActionResult AddUserOfflineMusic()
        {
            return View();
        }
        public IActionResult ChannelList() 
        {
            return View();
        }
        [HttpGet("EditChannel/{id}")]

        public IActionResult EditChannel(int Id)
        {
            return View();
        }

        public IActionResult AddChannel()
        {
            return View();
        }

        public IActionResult GroupManagement()
        {
            return View();
        }
        public IActionResult EditUser(string UserId)
		{
			return View();
		}
        public async Task<IActionResult> GetAllUsersAdmin()
        {
            return View();
        }
        [HttpGet("RequestedSongs/{id}")]
        public async Task<IActionResult> RequestedSongs()
        {
            return View();
        }
        public async Task<IActionResult> RequestedSongsList()
        {
            return View();
        }
        public async Task<IActionResult> StartUpAds()
		{
			return View();
		}
        public async Task<IActionResult> RSSGenerator()
        {
            return View();
        }
        public async Task<IActionResult> CustomRSSGenerator()
        {
            return View();
        }
    }
}
