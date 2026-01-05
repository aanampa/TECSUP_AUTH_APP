using System.Data;
using System.Data.SqlClient;
using AuthProject.Models;
using Microsoft.Extensions.Configuration;

namespace AuthProject.Services
{
    public class AuthService : IAuthService
    {
        private readonly string _connectionString;
        private readonly NLogService _logger;

        public AuthService(IConfiguration configuration, NLogService logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
            _logger = logger;
        }

        public async Task<Usuario?> AuthenticateAsync(string email, string password)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = "SELECT * FROM Usuario WHERE Email = @Email AND Password = @Password";

                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@Email", email);
                command.Parameters.AddWithValue("@Password", password);

                using var reader = await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    return MapUsuarioFromReader(reader);
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error en autenticación: {ex.Message}", ex);
                return null;
            }
        }

        public async Task<Usuario?> GetUserByEmailAsync(string email)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = "SELECT * FROM Usuario WHERE Email = @Email";

                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@Email", email);

                using var reader = await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    return MapUsuarioFromReader(reader);
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error obteniendo usuario: {ex.Message}", ex);
                return null;
            }
        }

        public async Task<bool> ValidateMFACodeAsync(string email, string code)
        {
            try
            {
                var user = await GetUserByEmailAsync(email);
                if (user == null || string.IsNullOrEmpty(user.GoogleAuthKey))
                    return false;

                var googleAuthService = new GoogleAuthService(_logger);
                return googleAuthService.ValidateCode(user.GoogleAuthKey, code);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error validando MFA: {ex.Message}", ex);
                return false;
            }
        }

        public async Task SetupGoogleAuthenticatorAsync(string email, string authKey)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = "UPDATE Usuario SET GoogleAuthKey = @AuthKey, IsGoogleAuthEnabled = 1 WHERE Email = @Email";

                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@AuthKey", authKey);
                command.Parameters.AddWithValue("@Email", email);

                await command.ExecuteNonQueryAsync();
                _logger.LogInfo($"Google Authenticator configurado para: {email}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error configurando Google Auth: {ex.Message}", ex);
                throw;
            }
        }

        public async Task EnableTwoFactorAsync(string email)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = "UPDATE Usuario SET TwoFactorEnabled = 1 WHERE Email = @Email";

                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@Email", email);

                await command.ExecuteNonQueryAsync();
                _logger.LogInfo($"2FA habilitado para: {email}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error habilitando 2FA: {ex.Message}", ex);
                throw;
            }
        }

        public async Task<Usuario?> GetOrCreateUserFromGoogleAsync(string email, string name, string googleId)
        {
            try
            {
                var existingUser = await GetUserByEmailAsync(email);

                if (existingUser != null)
                {
                    _logger.LogInfo($"Usuario existente autenticado con Google: {email}");
                    return existingUser;
                }

                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                var query = @"INSERT INTO Usuario (Email, Password, Nombre, Rol, Departamento, GoogleAuthKey, IsGoogleAuthEnabled, TwoFactorEnabled, FechaCreacion)
                              VALUES (@Email, @Password, @Nombre, @Rol, @Departamento, NULL, 0, 0, GETDATE());
                              SELECT SCOPE_IDENTITY();";

                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@Email", email);
                command.Parameters.AddWithValue("@Password", $"google_{Guid.NewGuid()}");
                command.Parameters.AddWithValue("@Nombre", name);
                command.Parameters.AddWithValue("@Rol", "Usuario");
                command.Parameters.AddWithValue("@Departamento", "Externo");

                var newUserId = await command.ExecuteScalarAsync();

                if (newUserId != null)
                {
                    _logger.LogInfo($"Nuevo usuario creado desde Google: {email}");
                    return await GetUserByEmailAsync(email);
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error creando usuario desde Google: {ex.Message}", ex);
                return null;
            }
        }

        private Usuario MapUsuarioFromReader(SqlDataReader reader)
        {
            return new Usuario
            {
                Id = (int)reader["Id"],
                Email = (string)reader["Email"],
                Password = (string)reader["Password"],
                Nombre = (string)reader["Nombre"],
                Rol = (string)reader["Rol"],
                Departamento = (string)reader["Departamento"],
                GoogleAuthKey = reader["GoogleAuthKey"] as string,
                IsGoogleAuthEnabled = (bool)reader["IsGoogleAuthEnabled"],
                TwoFactorEnabled = (bool)reader["TwoFactorEnabled"],
                FechaCreacion = (DateTime)reader["FechaCreacion"]
            };
        }
    }
}