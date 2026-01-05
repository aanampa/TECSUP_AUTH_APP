using AuthProject.Models;

namespace AuthProject.Services
{
    public interface IAuthService
    {
        Task<Usuario?> AuthenticateAsync(string email, string password);
        Task<Usuario?> GetUserByEmailAsync(string email);
        Task<bool> ValidateMFACodeAsync(string email, string code);
        Task SetupGoogleAuthenticatorAsync(string email, string authKey);
        Task EnableTwoFactorAsync(string email);
        Task<Usuario?> GetOrCreateUserFromGoogleAsync(string email, string name, string googleId);
    }
}