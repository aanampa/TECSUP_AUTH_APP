using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AuthProject.Services;

namespace AuthProject.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly NLogService _logger;

        public DashboardController(NLogService logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            try
            {
                var userName = User.Identity?.Name;
                var userEmail = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;

                _logger.LogInfo($"Dashboard accedido por: {userName} ({userEmail})");

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error en dashboard: {ex.Message}", ex);
                return RedirectToAction("Login", "Account");
            }
        }
    }
}