using System.Text;
using LabSphere.Infrastructure.Identity;
using LabSphere.Web.Services;
using LabSphere.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace LabSphere.Web.Controllers;

[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AccountController(UserManager<AppUser> users, SignInManager<AppUser> signIn, AccountMail mail, ILogger<AccountController> logger, AccountProvisioning provisioning, LabSphere.Infrastructure.Data.AppIdentityDbContext identity) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null) => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Workspace") : View(new LoginModel { ReturnUrl = SafeReturn(returnUrl) });

    [AllowAnonymous, HttpPost, EnableRateLimiting("account")]
    public async Task<IActionResult> Login(LoginModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByEmailAsync(model.Email.Trim());
        if (user is not null && user.IsActive && await provisioning.Eligible(user))
        {
            var result = await signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
            if (result.RequiresTwoFactor) return RedirectToAction(nameof(TwoFactor), new { model.RememberMe, returnUrl = SafeReturn(model.ReturnUrl) });
            if (result.Succeeded) { await RecordLogin(user); return Go(model.ReturnUrl); }
        }
        ModelState.AddModelError("", "Sign-in unsuccessful. Check your credentials, verify your email, or try again later.");
        return View(model);
    }
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> TwoFactor(bool rememberMe = false, string? returnUrl = null)
    {
        if (await signIn.GetTwoFactorAuthenticationUserAsync() is not { IsActive: true, EmailConfirmed: true }) return RedirectToAction(nameof(Login));
        return View(new TwoFactorModel { RememberMe = rememberMe, ReturnUrl = SafeReturn(returnUrl) });
    }
    [AllowAnonymous, HttpPost, EnableRateLimiting("account")]
    public async Task<IActionResult> TwoFactor(TwoFactorModel model)
    {
        var user = await signIn.GetTwoFactorAuthenticationUserAsync();
        if (user is not { IsActive: true, EmailConfirmed: true } || !await provisioning.Eligible(user)) return RedirectToAction(nameof(Login));
        if (!ModelState.IsValid) return View(model);
        var code = model.Code.Replace(" ", "");
        var result = model.RecoveryCode ? await signIn.TwoFactorRecoveryCodeSignInAsync(code) : await signIn.TwoFactorAuthenticatorSignInAsync(code.Replace("-", ""), model.RememberMe, false);
        if (result.Succeeded) { await RecordLogin(user); return Go(model.ReturnUrl); }
        ModelState.AddModelError("", "The verification code could not be accepted."); return View(model);
    }
    [AllowAnonymous, HttpGet]
    public IActionResult Resend() => View(new EmailModel());
    [AllowAnonymous, HttpPost, EnableRateLimiting("account")]
    public async Task<IActionResult> Resend(EmailModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByEmailAsync(model.Email.Trim());
        if (user is { IsActive: true, EmailConfirmed: false } && await provisioning.Eligible(user)) await provisioning.SendActivation(user, Request);
        return VerificationMessage();
    }
    [AllowAnonymous, HttpGet]
    public IActionResult ConfirmEmail(string userId, string token) => View(new ConfirmModel { UserId = userId, Token = token });
    [AllowAnonymous, HttpPost, EnableRateLimiting("account")]
    public async Task<IActionResult> ConfirmEmail(ConfirmModel model)
    {
        var user = ModelState.IsValid ? await users.FindByIdAsync(model.UserId) : null;
        if (user is not { IsActive: true } || !await provisioning.Eligible(user) || !await users.HasPasswordAsync(user) || !TryDecode(model.Token, out var token)) return Message("Link unavailable", "Request a new confirmation link.", "Resend verification", nameof(Resend));
        var result = await users.ConfirmEmailAsync(user, token);
        return result.Succeeded ? Message("Email verified", "Your email is verified. Contact your administrator for access.") : Message("Link unavailable", "This confirmation link is invalid or expired.", "Resend verification", nameof(Resend));
    }
    [AllowAnonymous, HttpGet]
    public IActionResult ForgotPassword() => View(new EmailModel());
    [AllowAnonymous, HttpPost, EnableRateLimiting("account")]
    public async Task<IActionResult> ForgotPassword(EmailModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByEmailAsync(model.Email.Trim());
        if (user is { IsActive: true, EmailConfirmed: true } && await provisioning.Eligible(user))
        {
            var token = Encode(await users.GeneratePasswordResetTokenAsync(user));
            await SendLink(user, "ResetPassword", token, "Reset your LabSphere password", "Open this link to reset your password. Ignore it if you did not request a reset.");
        }
        return Message("Check your inbox", "If a verified account matches the address, a password reset link can be sent. Check spam or contact your administrator if it does not arrive.");
    }
    [AllowAnonymous, HttpGet]
    public IActionResult ResetPassword(string userId, string token) => View(new ResetModel { UserId = userId, Token = token });
    [AllowAnonymous, HttpPost, EnableRateLimiting("account")]
    public async Task<IActionResult> ResetPassword(ResetModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByIdAsync(model.UserId);
        if (user is not { IsActive: true } || !await provisioning.Eligible(user) || (!user.EmailConfirmed && await users.HasPasswordAsync(user)) || !TryDecode(model.Token, out var token)) return Message("Link unavailable", "Request a fresh activation or password reset link.", "Request activation", nameof(Resend));
        await using var tx = await identity.Database.BeginTransactionAsync();
        var result = await users.ResetPasswordAsync(user, token, model.Password);
        if (!result.Succeeded) { AddErrors(result); return View(model); }
        if (!user.EmailConfirmed) { user.EmailConfirmed=true; var confirmed=await users.UpdateAsync(user); if(!confirmed.Succeeded){AddErrors(confirmed);return View(model);} }
        await tx.CommitAsync();
        return Message("Account ready", "Sign in with your new password. Existing sessions have been invalidated.");
    }
    [Authorize, HttpPost]
    public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction("Index", "Home"); }
    [AllowAnonymous, HttpGet] public IActionResult AccessDenied() { Response.StatusCode = 403; return Message("Access restricted", "Your account does not have the permissions required for this page.", "Your workspaces", "Workspaces"); }
    [Authorize, HttpGet]
    public async Task<IActionResult> Profile()
    {
        var u = await users.GetUserAsync(User); if (u is null) return Challenge();
        ViewBag.Email = u.Email;
        return View(new ProfileModel { FirstName = u.FirstName, LastName = u.LastName, JobTitle = u.JobTitle, Country = u.Country, Biography = u.Biography, TimeZoneId = u.TimeZoneId });
    }
    [Authorize, HttpPost]
    public async Task<IActionResult> Profile(ProfileModel model)
    {
        var u = await users.GetUserAsync(User); if (u is null) return Challenge(); ViewBag.Email = u.Email;
        if (ModelState.IsValid) { try { _ = TimeZoneInfo.FindSystemTimeZoneById(model.TimeZoneId); } catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException) { ModelState.AddModelError(nameof(model.TimeZoneId), "Enter a valid time zone, e.g. Africa/Johannesburg or UTC."); } }
        if (!ModelState.IsValid) return View(model);
        u.FirstName = model.FirstName.Trim(); u.LastName = model.LastName.Trim(); u.JobTitle = model.JobTitle?.Trim(); u.Country = model.Country?.Trim(); u.Biography = model.Biography?.Trim(); u.TimeZoneId = model.TimeZoneId; u.UpdatedAt = DateTimeOffset.UtcNow;
        var result = await users.UpdateAsync(u); if (!result.Succeeded) { AddErrors(result); return View(model); }
        await signIn.RefreshSignInAsync(u); TempData["Success"] = "Profile updated."; return RedirectToAction(nameof(Profile));
    }
    [Authorize, HttpGet] public IActionResult ChangePassword() => View(new ChangePasswordModel());
    [Authorize, HttpPost, EnableRateLimiting("account")]
    public async Task<IActionResult> ChangePassword(ChangePasswordModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.GetUserAsync(User); if (user is null) return Challenge();
        var result = await users.ChangePasswordAsync(user, model.CurrentPassword, model.Password);
        if (!result.Succeeded) { AddErrors(result); return View(model); }
        await signIn.RefreshSignInAsync(user); TempData["Success"] = "Password changed."; return RedirectToAction(nameof(Profile));
    }
    [Authorize, HttpGet] public async Task<IActionResult> Security()
    {
        var u=await users.GetUserAsync(User);if(u is null)return Challenge();ViewBag.Enabled=u.TwoFactorEnabled;return View(new MfaModel());
    }
    [Authorize, HttpPost, EnableRateLimiting("account")] public async Task<IActionResult> BeginAuthenticator(MfaModel model)
    {
        var u=await users.GetUserAsync(User);if(u is null)return Challenge();if(u.TwoFactorEnabled)return RedirectToAction(nameof(Security));
        if(!ModelState.IsValid||!await users.CheckPasswordAsync(u,model.Password)){TempData["Error"]="Enter your current password.";return RedirectToAction(nameof(Security));}
        if(string.IsNullOrEmpty(await users.GetAuthenticatorKeyAsync(u))){var reset=await users.ResetAuthenticatorKeyAsync(u);if(!reset.Succeeded){TempData["Error"]="Authenticator setup could not start.";return RedirectToAction(nameof(Security));}await signIn.RefreshSignInAsync(u);}
        ViewBag.Key=await users.GetAuthenticatorKeyAsync(u);ModelState.Clear();return View("Authenticator",new MfaModel());
    }
    [Authorize, HttpPost, EnableRateLimiting("account")] public async Task<IActionResult> EnableAuthenticator(MfaModel model)
    {
        var u=await users.GetUserAsync(User);if(u is null)return Challenge();if(u.TwoFactorEnabled)return RedirectToAction(nameof(Security));
        var key=await users.GetAuthenticatorKeyAsync(u);if(string.IsNullOrWhiteSpace(key))return RedirectToAction(nameof(Security));
        var code=(model.Code??"").Replace(" ","").Replace("-","");
        if(!ModelState.IsValid||!await users.CheckPasswordAsync(u,model.Password)||!await users.VerifyTwoFactorTokenAsync(u,users.Options.Tokens.AuthenticatorTokenProvider,code)){ModelState.AddModelError("","Password or authenticator code was not accepted.");ViewBag.Key=key;return View("Authenticator",model);}
        var codes=await users.GenerateNewTwoFactorRecoveryCodesAsync(u,10);if(codes is null){TempData["Error"]="Recovery codes could not be generated.";return RedirectToAction(nameof(Security));}
        var enabled=await users.SetTwoFactorEnabledAsync(u,true);if(!enabled.Succeeded){TempData["Error"]="Authenticator could not be enabled.";return RedirectToAction(nameof(Security));}
        await users.UpdateSecurityStampAsync(u);await signIn.RefreshSignInAsync(u);return View("RecoveryCodes",codes.ToArray());
    }
    [Authorize, HttpPost, EnableRateLimiting("account")] public async Task<IActionResult> DisableAuthenticator(MfaModel model)
    {
        var u=await users.GetUserAsync(User);if(u is null)return Challenge();if(!u.TwoFactorEnabled)return RedirectToAction(nameof(Security));
        var code=(model.Code??"").Replace(" ","").Replace("-","");if(!ModelState.IsValid||!await users.CheckPasswordAsync(u,model.Password)||!await users.VerifyTwoFactorTokenAsync(u,users.Options.Tokens.AuthenticatorTokenProvider,code)){TempData["Error"]="Password or authenticator code was not accepted.";return RedirectToAction(nameof(Security));}
        var result=await users.SetTwoFactorEnabledAsync(u,false);if(!result.Succeeded){TempData["Error"]="Authenticator could not be disabled.";return RedirectToAction(nameof(Security));}await users.ResetAuthenticatorKeyAsync(u);await users.UpdateSecurityStampAsync(u);await signIn.RefreshSignInAsync(u);TempData["Success"]="Authenticator disabled.";return RedirectToAction(nameof(Security));
    }
    [Authorize, HttpGet] public IActionResult Workspaces() => RedirectToAction("Index", "Workspace");
    private string? SafeReturn(string? url) => Url.IsLocalUrl(url) ? url : null;
    private IActionResult Go(string? url) => SafeReturn(url) is string local ? LocalRedirect(local) : RedirectToAction("Index", "Workspace");
    private async Task RecordLogin(AppUser user) { user.LastLoginAt = DateTimeOffset.UtcNow; var r = await users.UpdateAsync(user); if (!r.Succeeded) logger.LogWarning("Could not update last sign-in timestamp."); }
    private void AddErrors(IdentityResult r) { foreach (var error in r.Errors) ModelState.AddModelError("", error.Description); }
    private static string Encode(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
    private static bool TryDecode(string? encoded, out string token) { token = ""; if (string.IsNullOrWhiteSpace(encoded) || encoded.Length > 4096) return false; try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encoded)); return true; } catch (FormatException) { return false; } }
    private async Task SendLink(AppUser user, string action, string token, string subject, string body)
    {
        try { var path = Url.Action(action, "Account", new { userId = user.Id, token })!; await mail.SendAsync(user.Email!, subject, $"{body}\n\n{mail.AbsoluteLink(path, Request)}"); }
        catch (InvalidOperationException) { logger.LogWarning("Account link configuration is incomplete."); }
    }
    private IActionResult VerificationMessage() => Message("Check your inbox", "If your administrator has provisioned your account, an activation link can be sent. Set your password before signing in. Check spam or contact your administrator.", "Resend verification", nameof(Resend));
    private IActionResult Message(string title, string description, string actionText = "Return to sign in", string action = "Login") => View("Message", new MessageModel(title, description, actionText, action));
}
