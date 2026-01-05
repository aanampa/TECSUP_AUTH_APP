using Microsoft.AspNetCore.Mvc;
using AuthProject.Models;
using AuthProject.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AuthProject.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;
        private readonly GoogleAuthService _googleAuthService;
        private readonly NLogService _logger;

        public AccountController(IAuthService authService, GoogleAuthService googleAuthService, NLogService logger)
        {
            _authService = authService;
            _googleAuthService = googleAuthService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated ?? false)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View(model);

                var user = await _authService.GetUserByEmailAsync(model.Email);
                if (user == null)
                {
                    ModelState.AddModelError("", "Email no registrado");
                    _logger.LogWarning($"Intento de login con email no registrado: {model.Email}");
                    return View(model);
                }

                var authenticatedUser = await _authService.AuthenticateAsync(model.Email, model.Password);
                if (authenticatedUser == null)
                {
                    ModelState.AddModelError("", "Credenciales inválidas");
                    _logger.LogWarning($"Credenciales inválidas para: {model.Email}");
                    return View(model);
                }

                if (model.UseGoogleAuth && authenticatedUser.IsGoogleAuthEnabled)
                {
                    TempData["Email"] = model.Email;
                    TempData["RememberMe"] = model.RememberMe;
                    TempData["ReturnUrl"] = returnUrl;

                    _logger.LogInfo($"Usuario {model.Email} requiere MFA");
                    return RedirectToAction("LoginWithMFA");
                }

                await CreateUserSession(authenticatedUser, "Email");
                _logger.LogInfo($"Usuario {model.Email} autenticado exitosamente");

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Dashboard");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error en login: {ex.Message}", ex);
                ModelState.AddModelError("", "Error durante el inicio de sesión");
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult LoginWithMFA()
        {
            var email = TempData["Email"] as string;
            if (string.IsNullOrEmpty(email))
                return RedirectToAction("Login");

            var model = new GoogleAuthViewModel
            {
                Email = email,
                SetupRequired = false
            };

            TempData.Keep("Email");
            TempData.Keep("RememberMe");
            TempData.Keep("ReturnUrl");

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LoginWithMFA(GoogleAuthViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View(model);

                var email = TempData["Email"] as string;
                if (string.IsNullOrEmpty(email))
                    return RedirectToAction("Login");

                var isValid = await _authService.ValidateMFACodeAsync(email, model.Code);
                if (!isValid)
                {
                    ModelState.AddModelError("", "Código de verificación inválido");
                    _logger.LogWarning($"Código MFA inválido para: {email}");
                    return View(model);
                }

                var user = await _authService.GetUserByEmailAsync(email);
                if (user != null)
                {
                    await CreateUserSession(user, "Email+MFA");
                    _logger.LogInfo($"Usuario {email} autenticado con MFA exitosamente");

                    var returnUrl = TempData["ReturnUrl"] as string;
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                        return Redirect(returnUrl);

                    return RedirectToAction("Index", "Dashboard");
                }

                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error en login MFA: {ex.Message}", ex);
                ModelState.AddModelError("", "Error durante la verificación MFA");
                return View(model);
            }
        }

        [HttpGet]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> SetupGoogleAuth()
        {
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail))
                return RedirectToAction("Login");

            var user = await _authService.GetUserByEmailAsync(userEmail);
            if (user == null)
                return RedirectToAction("Logout");

            if (user.IsGoogleAuthEnabled)
            {
                var currentCode = _googleAuthService.GetCurrentCode(user.GoogleAuthKey!);
                var remainingSeconds = _googleAuthService.GetRemainingSeconds();

                ViewData["CurrentCode"] = currentCode;
                ViewData["RemainingSeconds"] = remainingSeconds;
                ViewData["IsConfigured"] = true;

                return View(new GoogleAuthViewModel
                {
                    Email = userEmail,
                    SetupRequired = false
                });
            }

            var secretKey = _googleAuthService.GenerateSecretKey();
            var qrCodeUrl = _googleAuthService.GenerateQrCodeUrl(userEmail, secretKey);
            var qrCodeBytes = _googleAuthService.GenerateQrCodeImage(qrCodeUrl);
            var qrCodeBase64 = Convert.ToBase64String(qrCodeBytes);

            var model = new GoogleAuthViewModel
            {
                Email = userEmail,
                GoogleAuthKey = secretKey,
                QrCodeUrl = $"data:image/png;base64,{qrCodeBase64}",
                SetupRequired = true
            };

            HttpContext.Session.SetString("TempAuthKey", secretKey);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> VerifyGoogleAuthSetup(GoogleAuthViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View("SetupGoogleAuth", model);

                var secretKey = HttpContext.Session.GetString("TempAuthKey");
                if (string.IsNullOrEmpty(secretKey))
                {
                    ModelState.AddModelError("", "La sesión ha expirado. Por favor, comienza de nuevo.");
                    return View("SetupGoogleAuth", model);
                }

                var isValid = _googleAuthService.ValidateCode(secretKey, model.Code);
                if (!isValid)
                {
                    ModelState.AddModelError("", "Código de verificación inválido");
                    _logger.LogWarning($"Código de setup inválido para: {model.Email}");
                    return View("SetupGoogleAuth", model);
                }

                await _authService.SetupGoogleAuthenticatorAsync(model.Email, secretKey);
                await _authService.EnableTwoFactorAsync(model.Email);

                HttpContext.Session.Remove("TempAuthKey");

                _logger.LogInfo($"Google Auth configurado exitosamente para: {model.Email}");

                TempData["SuccessMessage"] = "Google Authenticator configurado exitosamente.";
                return RedirectToAction("Index", "Dashboard");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error configurando Google Auth: {ex.Message}", ex);
                ModelState.AddModelError("", "Error durante la configuración");
                return View("SetupGoogleAuth", model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var email = User.FindFirst(ClaimTypes.Email)?.Value;
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            _logger.LogInfo($"Usuario {email} cerró sesión");
            return RedirectToAction("Login");
        }

        private async Task CreateUserSession(Usuario user, string authMethod)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.Nombre),
                new Claim(ClaimTypes.Role, user.Rol),
                new Claim("Departamento", user.Departamento),
                new Claim("AuthMethod", authMethod)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
        }
    }
}