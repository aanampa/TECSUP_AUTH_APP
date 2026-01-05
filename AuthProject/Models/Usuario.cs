using System.ComponentModel.DataAnnotations;

namespace AuthProject.Models
{
    public class Usuario
    {
        public int Id { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        public string Rol { get; set; } = string.Empty;

        [Required]
        public string Departamento { get; set; } = string.Empty;

        public string? GoogleAuthKey { get; set; }
        public bool IsGoogleAuthEnabled { get; set; }
        public bool TwoFactorEnabled { get; set; }
        public DateTime FechaCreacion { get; set; }
    }
}