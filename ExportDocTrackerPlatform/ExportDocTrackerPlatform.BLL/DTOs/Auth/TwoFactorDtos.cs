using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Auth
{
    public class TwoFactorSetupDto
    {
        [Required(ErrorMessage = "Current password is required")]
        public string password { get; set; } = string.Empty;
    }

    public class TwoFactorSetupResponseDto
    {
        public string secret { get; set; } = string.Empty;
        public string otpauth_uri { get; set; } = string.Empty;
        public bool already_enabled { get; set; }
    }

    public class TwoFactorCodeDto
    {
        [Required(ErrorMessage = "Current password is required")]
        public string password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Verification code is required")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Verification code must be 6 digits")]
        public string code { get; set; } = string.Empty;
    }

    public class TwoFactorDisableDto
    {
        [Required(ErrorMessage = "Current password is required")]
        public string password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Verification code is required")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Verification code must be 6 digits")]
        public string code { get; set; } = string.Empty;
    }

    public class TwoFactorRecoverDto
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress]
        public string email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        public string password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Recovery code is required")]
        [MinLength(6)]
        public string recovery_code { get; set; } = string.Empty;
    }

    public class TwoFactorEnableResultDto
    {
        public bool two_factor_enabled { get; set; }
        public List<string> recovery_codes { get; set; } = new();
    }

    public class LoginResultDto
    {
        public bool requires_two_factor { get; set; }
        public string? message { get; set; }
        public int? remaining_recovery_codes { get; set; }
        public ExportDocTrackerPlatform.BLL.DTOs.Users.UserDto? user { get; set; }
    }
}
