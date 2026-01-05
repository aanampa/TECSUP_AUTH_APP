using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AuthProject.Models;
using AuthProject.Services;
using System.Security.Claims;

namespace AuthProject.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly IAuthService _authService;
        private readonly NLogService _logger;

        public HomeController(IAuthService authService, NLogService logger)
        {
            _authService = authService;
            _logger = logger;
        }

        public async Task<IActionResult> MisDatos()
        {
            try
            {
                var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
                if (string.IsNullOrEmpty(userEmail))
                    return RedirectToAction("Login", "Account");

                var user = await _authService.GetUserByEmailAsync(userEmail);
                if (user == null)
                    return RedirectToAction("Logout", "Account");

                _logger.LogInfo($"MisDatos accedido por: {userEmail}");

                return View(user);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error en MisDatos: {ex.Message}", ex);
                return RedirectToAction("Index", "Dashboard");
            }
        }

        [AllowAnonymous]
        public IActionResult Error()
        {
            return View();
        }

    }
}