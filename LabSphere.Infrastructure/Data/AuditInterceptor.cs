using System.Security.Claims;
using LabSphere.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace LabSphere.Infrastructure.Data;

public sealed class AuditInterceptor(IHttpContextAccessor http) : SaveChangesInterceptor
{
    private void Stamp(DbContext? context)
    {
        if (context is null) return;
        var user = http.HttpContext?.User;
        var id = user?.Identity?.IsAuthenticated == true ? user.FindFirstValue(ClaimTypes.NameIdentifier) : null;
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in context.ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added) entry.Entity.RecordCreation(id, now);
            if (entry.State == EntityState.Modified) entry.Entity.RecordUpdate(id, now);
        }
    }
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    { Stamp(eventData.Context); return result; }
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    { Stamp(eventData.Context); return ValueTask.FromResult(result); }
}
