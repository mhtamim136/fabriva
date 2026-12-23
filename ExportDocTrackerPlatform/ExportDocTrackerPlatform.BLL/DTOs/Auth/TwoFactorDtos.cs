using System.ComponentModel.DataAnnotations;

namespace ExportDocTrackerPlatform.BLL.DTOs.Auth
{
    public class TwoFactorSetupResponseDto
    {
        public string secret { get; set; } = string.Empty;
        public string otpauth_uri { get; set; } = string.Empty;
        public bool already_enabled { get; set; }
    }

    public class TwoFactorCodeDto
    {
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

    public class LoginResultDto
    {
        public bool requires_two_factor { get; set; }
        public string? message { get; set; }
        public ExportDocTrackerPlatform.BLL.DTOs.Users.UserDto? user { get; set; }
    }
}
