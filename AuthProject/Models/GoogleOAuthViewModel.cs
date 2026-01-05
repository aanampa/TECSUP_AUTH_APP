using System.ComponentModel.DataAnnotations;

namespace AuthProject.Models
{
    public class GoogleOAuthViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string GoogleId { get; set; } = string.Empty;

        [Required]
        public string Name { get; set; } = string.Empty;

        public string? Picture { get; set; }
        public string? Locale { get; set; }

        public bool IsNewUser { get; set; }
    }
}