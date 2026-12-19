using Microsoft.EntityFrameworkCore;
using LabSphere.Application.Interfaces;
using LabSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace LabSphere.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    private readonly UserManager<AppUser> _userManager;

    public CurrentUserService(
        IHttpContextAccessor httpContextAccessor,
        UserManager<AppUser> userManager)
    {
        _httpContextAccessor = httpContextAccessor;
        _userManager = userManager;
    }

    public async Task<string?> GetActiveUserIdAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var principal = _httpContextAccessor
            .HttpContext?.User;

        if (principal?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var id=_userManager.GetUserId(principal);
        var user=await _userManager.Users.AsNoTracking().SingleOrDefaultAsync(u=>u.Id==id,cancellationToken);

        if (user is null ||
            !user.IsActive ||
            !user.EmailConfirmed ||
            await _userManager.IsInRoleAsync(user, PlatformRoles.SuperAdmin) ||
            !await _userManager.IsInRoleAsync(user, PlatformRoles.ManagedUser))
        {
            return null;
        }

        return user.Id;
    }
}