using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Services;

namespace TrueCastMobileAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : HelperController
    {
        private readonly TruCastContext _dbContext;
        private IWebHostEnvironment _hostEnvironment;
        private readonly TokenBlacklistService _tokenBlacklistService;
        private readonly IConfiguration _configuration;
        public AuthController(TruCastContext dbContext, IWebHostEnvironment hostEnvironment, TokenBlacklistService tokenBlacklistService, IConfiguration configuration)
        {
            _dbContext = dbContext;
            _hostEnvironment = hostEnvironment;
            _tokenBlacklistService = tokenBlacklistService;
            _configuration = configuration;
        }
    }
}
