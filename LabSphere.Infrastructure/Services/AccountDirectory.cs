using LabSphere.Application.Interfaces;
using LabSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace LabSphere.Infrastructure.Services;

public sealed class AccountDirectory(UserManager<AppUser> users) : IAccountDirectory
{
    public async Task<string?> FindVerifiedActiveUserIdAsync(string email)
    {
        var user = await users.FindByEmailAsync(email);
        return user is { IsActive: true, EmailConfirmed: true } && await users.IsInRoleAsync(user, PlatformRoles.ManagedUser) && !await users.IsInRoleAsync(user, PlatformRoles.SuperAdmin) ? user.Id : null;
    }
}
