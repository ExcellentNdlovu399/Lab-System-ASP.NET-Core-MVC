using LabSphere.Application.DTOs.Laboratories;
using LabSphere.Application.DTOs.Workspaces;
using LabSphere.Application.Interfaces;
using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;
using LabSphere.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace LabSphere.Infrastructure.Services;

public sealed class WorkspaceReadStore(AppDbContext db) : IWorkspaceReadStore
{
    private const int PageSize = 12;
    private static readonly Expression<Func<Laboratory, LaboratoryDto>> LabProjection = l => new LaboratoryDto(
        l.Id, l.OrganizationId, l.DepartmentId, l.Name, l.Code, l.Description, l.Building, l.RoomNumber, l.Capacity, l.IsActive, l.CreatedAt);
    private IQueryable<Laboratory> Labs(Guid id) => db.Laboratories.AsNoTracking().Where(l => l.OrganizationId == id);
    private IQueryable<Department> Depts(Guid id) => db.Departments.AsNoTracking().Where(d => d.OrganizationId == id);
    private IQueryable<DepartmentItem> DeptItems(IQueryable<Department> query) => query.Select(d => new DepartmentItem(
        d.Id, d.Name, d.Description, d.IsActive, db.Laboratories.Count(l => l.OrganizationId == d.OrganizationId && l.DepartmentId == d.Id)));
    public async Task<WorkspaceOverview> OverviewAsync(Guid id, OrganizationRole role, CancellationToken ct)
    {
        var org = await db.Organizations.AsNoTracking().SingleAsync(o => o.Id == id, ct);
        var labs = Labs(id);
        var departments = await Depts(id).CountAsync(ct);
        var count = await labs.CountAsync(ct);
        var active = await labs.CountAsync(l => l.IsActive, ct);
        var capacity = await labs.Where(l => l.IsActive).SumAsync(l => (int?)l.Capacity, ct) ?? 0;
        var members = await db.OrganizationMembers.CountAsync(m => m.OrganizationId == id && m.IsActive, ct);
        var recent = await labs.OrderByDescending(l => l.CreatedAt).ThenBy(l => l.Id).Take(5).Select(LabProjection).ToListAsync(ct);
        var summary = await DeptItems(Depts(id).OrderBy(d => d.Name).ThenBy(d => d.Id).Take(6)).ToListAsync(ct);
        return new(id, org.Name, org.Type, org.Country, role, departments, count, active, members, capacity, recent, summary);
    }
    public async Task<LaboratoryPage> LaboratoriesAsync(Guid id, string search, string status, Guid? departmentId, int page, CancellationToken ct)
    {
        var q = Labs(id);
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(l => l.Name.Contains(search) || l.Code.Contains(search) || (l.Building != null && l.Building.Contains(search)));
        if (status == "active") q = q.Where(l => l.IsActive);
        if (status == "inactive") q = q.Where(l => !l.IsActive);
        if (departmentId.HasValue) q = q.Where(l => l.DepartmentId == departmentId);
        var total = await q.CountAsync(ct);
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)));
        var items = await q.OrderBy(l => l.Name).ThenBy(l => l.Id).Skip((page - 1) * PageSize).Take(PageSize).Select(LabProjection).ToListAsync(ct);
        return new(items, total, page, PageSize, search, status, departmentId);
    }
    public async Task<DepartmentPage> DepartmentsAsync(Guid id, string search, int page, CancellationToken ct)
    {
        var q = Depts(id);
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(d => d.Name.Contains(search));
        var total = await q.CountAsync(ct);
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)));
        var items = await DeptItems(q.OrderBy(d => d.Name).ThenBy(d => d.Id).Skip((page - 1) * PageSize).Take(PageSize)).ToListAsync(ct);
        return new(items, total, page, PageSize, search);
    }
    public async Task<IReadOnlyList<DepartmentItem>> DepartmentOptionsAsync(Guid id, CancellationToken ct) =>
        await DeptItems(Depts(id).Where(d => d.IsActive).OrderBy(d => d.Name).ThenBy(d => d.Id)).ToListAsync(ct);
    public async Task<MemberPage> MembersAsync(Guid id, int page, CancellationToken ct)
    {
        var q = db.OrganizationMembers.AsNoTracking().Where(m => m.OrganizationId == id);
        var total = await q.CountAsync(ct);
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)));
        var items = await q.OrderByDescending(m => m.JoinedAt).ThenBy(m => m.Id).Skip((page - 1) * PageSize).Take(PageSize)
            .Select(m => new MemberItem(m.Id, m.UserId, m.Role, m.IsActive, m.JoinedAt)).ToListAsync(ct);
        return new(items, total, page, PageSize);
    }
}
