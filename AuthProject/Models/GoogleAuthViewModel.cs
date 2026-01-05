using System.ComponentModel.DataAnnotations;

namespace AuthProject.Models
{
    public class GoogleAuthViewModel
    {
        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Código de verificación")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "El código debe tener 6 dígitos")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Solo se permiten números de 6 dígitos")]
        public string Code { get; set; } = string.Empty;

        public string? GoogleAuthKey { get; set; }
        public string? QrCodeUrl { get; set; }
        public bool SetupRequired { get; set; }

        public string? CurrentCode { get; set; }
        public int RemainingSeconds { get; set; }
    }
}