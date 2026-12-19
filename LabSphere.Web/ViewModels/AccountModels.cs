using System.ComponentModel.DataAnnotations;
namespace LabSphere.Web.ViewModels;
public sealed class LoginModel
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password), StringLength(256)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
public sealed class EmailModel { [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = ""; }
public sealed class ConfirmModel { [Required, StringLength(450)] public string UserId { get; set; } = ""; [Required, StringLength(4096)] public string Token { get; set; } = ""; }
public sealed class ResetModel
{
    [Required, StringLength(450)] public string UserId { get; set; } = "";
    [Required, StringLength(4096)] public string Token { get; set; } = "";
    [Required, StringLength(256, MinimumLength = 12), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
public sealed class TwoFactorModel
{
    [Required, StringLength(64)] public string Code { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
    public bool RecoveryCode { get; set; }
}
public sealed class ProfileModel
{
    [Required, StringLength(100)] public string FirstName { get; set; } = "";
    [Required, StringLength(100)] public string LastName { get; set; } = "";
    [StringLength(150)] public string? JobTitle { get; set; }
    [StringLength(100)] public string? Country { get; set; }
    [StringLength(2000)] public string? Biography { get; set; }
    [Required, StringLength(100)] public string TimeZoneId { get; set; } = "UTC";
}
public sealed class ChangePasswordModel
{
    [Required, DataType(DataType.Password)] public string CurrentPassword { get; set; } = "";
    [Required, StringLength(256, MinimumLength = 12), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
public sealed record MessageModel(string Title, string Description, string ActionText = "Return to sign in", string Action = "Login");
public sealed class MfaModel
{
    [Required, DataType(DataType.Password), StringLength(256)] public string Password { get; set; } = "";
    [StringLength(12)] public string? Code { get; set; }
}
