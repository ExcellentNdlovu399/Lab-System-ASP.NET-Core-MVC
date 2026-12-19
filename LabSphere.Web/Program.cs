using LabSphere.Application;
using LabSphere.Infrastructure;
using LabSphere.Infrastructure.Identity;
using LabSphere.Infrastructure.Seed;
using LabSphere.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
if (!builder.Environment.IsDevelopment())
{
    foreach (var name in new[] { "DefaultConnection", "IdentityConnection" })
    {
        var value = builder.Configuration.GetConnectionString(name);
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException($"Configure {name} for deployment.");
        var sql = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(value);
        if (sql.DataSource.Contains("(localdb)", StringComparison.OrdinalIgnoreCase) || sql.TrustServerCertificate)
            throw new InvalidOperationException($"Configure a production SQL Server and trusted TLS certificate for {name}.");
    }
}
builder.Services.AddControllersWithViews(o => { o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()); })
.AddMvcOptions(o => {
    o.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((value,field)=>$"Enter a valid value for {field}.");
    o.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(field=>$"{field} must be a number.");
});
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<AccountMail>();
builder.Services.AddScoped<AccountProvisioning>();
builder.Services.AddAuthorization(o => {
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    o.AddPolicy("TenantAccount",policy=>policy.RequireAuthenticatedUser().RequireRole(PlatformRoles.ManagedUser).RequireAssertion(c=>!c.User.IsInRole(PlatformRoles.SuperAdmin)));
});
builder.Services.Configure<Microsoft.AspNetCore.Antiforgery.AntiforgeryOptions>(o => o.Cookie.SecurePolicy = CookieSecurePolicy.Always);
builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(3));
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Events.OnValidatePrincipal = async context =>
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal?.Identity?.IsAuthenticated != true) return;
        var manager = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
        var user = await manager.GetUserAsync(context.Principal);
        if (user is not { IsActive: true, EmailConfirmed: true } ||
            !(await manager.IsInRoleAsync(user, PlatformRoles.SuperAdmin) || await manager.IsInRoleAsync(user, PlatformRoles.ManagedUser)))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("ai", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous", _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    o.AddPolicy("account", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 15, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
});
var app = builder.Build();
app.UseExceptionHandler("/Home/Error");
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");
app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data:; style-src 'self'; script-src 'self'; base-uri 'self'; frame-ancestors 'none'; form-action 'self'";
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.Use(async (context,next)=>{if(context.User.Identity?.IsAuthenticated==true)context.Response.Headers.CacheControl="no-store";await next();});
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("SeedSettings:Enabled"))
{
    try { await DatabaseInitializer.InitializeAsync(app.Services, app.Configuration); }
    catch (Exception ex) { app.Logger.LogCritical(ex, "Development initialization failed. Verify both migrations and User Secrets."); throw; }
}
app.Run();
