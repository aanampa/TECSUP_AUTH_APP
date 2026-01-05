using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AuthProject.Models;
using AuthProject.Services;
using System.Security.Claims;

namespace AuthProject.Controllers
{
    [AllowAnonymous]
    public class GoogleAuthController : Controller
    {
        private readonly IAuthService _authService;
        private readonly NLogService _logger;

        public GoogleAuthController(IAuthService authService, NLogService logger)
        {
            _authService = authService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = Url.Action("GoogleResponse", new { returnUrl = returnUrl })
            };

            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
        }

        [HttpGet]
        public async Task<IActionResult> GoogleResponse(string? returnUrl = null)
        {
            try
            {
                // Obtener resultado de autenticación
                var result = await HttpContext.AuthenticateAsync(GoogleDefaults.AuthenticationScheme);

                if (!result.Succeeded)
                {
                    _logger.LogWarning($"Autenticación Google fallida: {result.Failure?.Message}");
                    TempData["ErrorMessage"] = "Error en autenticación con Google";
                    return RedirectToAction("Login", "Account");
                }

                // Obtener información del usuario desde Google
                var claims = result.Principal.Claims.ToList();

                var email = claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
                var name = claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;
                var googleId = claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
                var picture = claims.FirstOrDefault(c => c.Type == "picture")?.Value;
                var locale = claims.FirstOrDefault(c => c.Type == "locale")?.Value;

                if (string.IsNullOrEmpty(email))
                {
                    _logger.LogWarning("Email no encontrado en claims de Google");
                    TempData["ErrorMessage"] = "No se pudo obtener el email de Google";
                    return RedirectToAction("Login", "Account");
                }

                // Buscar o crear usuario
                var user = await _authService.GetUserByEmailAsync(email);
                var isNewUser = false;

                if (user == null)
                {
                    // Crear nuevo usuario desde Google
                    user = await _authService.GetOrCreateUserFromGoogleAsync(email, name ?? email, googleId ?? "");
                    isNewUser = user != null;

                    if (user == null)
                    {
                        _logger.LogError($"No se pudo crear usuario para email: {email}");
                        TempData["ErrorMessage"] = "Error al crear usuario desde Google";
                        return RedirectToAction("Login", "Account");
                    }

                    _logger.LogInfo($"Nuevo usuario creado desde Google: {email}");
                }
                else
                {
                    _logger.LogInfo($"Usuario existente autenticado con Google: {email}");
                }

                // Crear sesión de aplicación
                await CreateApplicationSession(user, "Google");

                // Limpiar cookie de autenticación externa
                await HttpContext.SignOutAsync(GoogleDefaults.AuthenticationScheme);

                _logger.LogInfo($"Usuario {email} autenticado exitosamente con Google (Nuevo: {isNewUser})");

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Dashboard");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error en respuesta Google: {ex.Message}", ex);
                TempData["ErrorMessage"] = "Error procesando autenticación de Google";
                return RedirectToAction("Login", "Account");
            }
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LinkGoogleAccount()
        {
            try
            {
                var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
                if (string.IsNullOrEmpty(userEmail))
                    return RedirectToAction("Login", "Account");

                var properties = new AuthenticationProperties
                {
                    RedirectUri = Url.Action("LinkGoogleResponse"),
                    Items = { { "link_account", "true" } }
                };

                return Challenge(properties, GoogleDefaults.AuthenticationScheme);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error vinculando cuenta Google: {ex.Message}", ex);
                TempData["ErrorMessage"] = "Error al vincular cuenta de Google";
                return RedirectToAction("MisDatos", "Home");
            }
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> LinkGoogleResponse()
        {
            try
            {
                var result = await HttpContext.AuthenticateAsync(GoogleDefaults.AuthenticationScheme);

                if (result.Succeeded)
                {
                    var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
                    var googleEmail = result.Principal.FindFirst(ClaimTypes.Email)?.Value;

                    _logger.LogInfo($"Cuenta Google vinculada: Usuario={userEmail}, Google={googleEmail}");

                    // Aquí podrías guardar la relación en la base de datos
                    // Ejemplo: await _authService.LinkGoogleAccountAsync(userEmail, googleEmail);

                    TempData["SuccessMessage"] = "Cuenta de Google vinculada exitosamente.";
                }

                // Limpiar cookie de autenticación externa
                await HttpContext.SignOutAsync(GoogleDefaults.AuthenticationScheme);

                return RedirectToAction("MisDatos", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error en respuesta de vinculación Google: {ex.Message}", ex);
                TempData["ErrorMessage"] = "Error al vincular cuenta de Google";
                return RedirectToAction("MisDatos", "Home");
            }
        }

        private async Task CreateApplicationSession(Usuario user, string authMethod)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.Nombre),
                new Claim(ClaimTypes.Role, user.Rol),
                new Claim("Departamento", user.Departamento),
                new Claim("AuthMethod", authMethod),
                new Claim("AuthProvider", "Google")
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8),
                IssuedUtc = DateTimeOffset.UtcNow
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
        }
    }
}