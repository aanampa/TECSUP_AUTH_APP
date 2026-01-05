using AuthProject.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using NLog;
using NLog.Web;

var logger = NLog.LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Configuración de NLog
    builder.Logging.ClearProviders();
    builder.Host.UseNLog();

    // Configuración de servicios
    builder.Services.AddControllersWithViews();
    builder.Services.AddHttpContextAccessor();

    // Configuración de autenticación con Google OAuth
    var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
    var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];

    if (!string.IsNullOrEmpty(googleClientId) && !string.IsNullOrEmpty(googleClientSecret))
    {
        builder.Services.AddAuthentication(options =>
        {
            options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = GoogleDefaults.AuthenticationScheme;
        })
        .AddCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        })
        .AddGoogle(GoogleDefaults.AuthenticationScheme, options =>
        {
            options.ClientId = googleClientId;
            options.ClientSecret = googleClientSecret;
            options.CallbackPath = "/signin-google";
            options.SaveTokens = true;

            // Configuración correcta para ASP.NET Core 8
            options.ClaimActions.MapJsonKey("picture", "picture", "url");
            options.ClaimActions.MapJsonKey("locale", "locale", "string");
            options.ClaimActions.MapJsonKey("email_verified", "email_verified", "boolean");

            // Scopes para obtener información del usuario
            options.Scope.Add("profile");
            options.Scope.Add("email");

            // Opciones adicionales
            options.AccessType = "offline";
            options.AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
            options.TokenEndpoint = "https://oauth2.googleapis.com/token";
            options.UserInformationEndpoint = "https://www.googleapis.com/oauth2/v2/userinfo";

            // Eventos para logging
            options.Events.OnCreatingTicket = async context =>
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<NLogService>();
                var email = context.Identity?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
                logger.LogInfo($"Usuario autenticado con Google: {email}");
                await Task.CompletedTask;
            };

            options.Events.OnRemoteFailure = context =>
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<NLogService>();
                logger.LogError($"Error en autenticación Google: {context.Failure?.Message}", context.Failure);
                context.Response.Redirect("/Account/Login?error=google_auth_failed");
                context.HandleResponse();
                return Task.CompletedTask;
            };
        });
    }
    else
    {
        // Configuración sin Google OAuth (solo cookies)
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.LogoutPath = "/Account/Logout";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            });
    }

    // Configuración de sesión
    builder.Services.AddSession(options =>
    {
        options.IdleTimeout = TimeSpan.FromMinutes(30);
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });

    // Registrar servicios
    builder.Services.AddScoped<NLogService>();
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<GoogleAuthService>();

    // Configuración de base de datos
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrEmpty(connectionString))
    {
        connectionString = "Server=(localdb)\\mssqllocaldb;Database=AuthDB;Trusted_Connection=True;MultipleActiveResultSets=true";
    }
    builder.Services.AddSingleton(connectionString);

    var app = builder.Build();

    // Configuración del pipeline HTTP
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();

    app.UseRouting();

    app.UseAuthentication();
    app.UseAuthorization();
    app.UseSession();

    // Configuración de rutas
    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Account}/{action=Login}/{id?}");

    // Crear carpeta de logs
    var logPath = Path.Combine(app.Environment.ContentRootPath, "Logs");
    if (!Directory.Exists(logPath))
    {
        Directory.CreateDirectory(logPath);
    }

    app.Run();
}
catch (Exception ex)
{
    logger.Error(ex, "Stopped program because of exception");
    throw;
}
finally
{
    NLog.LogManager.Shutdown();
}