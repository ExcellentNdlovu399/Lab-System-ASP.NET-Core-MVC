using LabSphere.Application.Common;
using LabSphere.Application.DTOs.Laboratories;
using LabSphere.Application.DTOs.Workspaces;
using LabSphere.Application.Interfaces;
using LabSphere.Application.Repositories;
using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;

namespace LabSphere.Application.Services;

public sealed class WorkspaceService(IRepositoryWrapper repos, ICurrentUserService currentUser,
    ITenantAccessService access, IWorkspaceReadStore read, IAccountDirectory accounts, ILaboratoryService laboratoryService)
{
    public async Task<Result<WorkspaceOverview>> OverviewAsync(Guid id, CancellationToken ct)
    {
        var permission = await access.CheckAccessAsync(id, cancellationToken: ct);
        if (!permission.IsSuccess) return Result<WorkspaceOverview>.Failure(permission.Error, permission.Message);
        return Result<WorkspaceOverview>.Success(await read.OverviewAsync(id, permission.Value!.Role, ct));
    }
    public async Task<Result<LaboratoryPage>> LaboratoriesAsync(Guid id, string? search, string? status, Guid? departmentId, int page, CancellationToken ct)
    {
        var p = await access.CheckAccessAsync(id, cancellationToken: ct);
        if (!p.IsSuccess) return Result<LaboratoryPage>.Failure(p.Error, p.Message);
        return Result<LaboratoryPage>.Success(await read.LaboratoriesAsync(id, CleanSearch(search), status is "active" or "inactive" ? status : "all", departmentId, page, ct));
    }
    public async Task<Result<DepartmentPage>> DepartmentsAsync(Guid id, string? search, int page, CancellationToken ct)
    {
        var p = await access.CheckAccessAsync(id, cancellationToken: ct);
        if (!p.IsSuccess) return Result<DepartmentPage>.Failure(p.Error, p.Message);
        return Result<DepartmentPage>.Success(await read.DepartmentsAsync(id, CleanSearch(search), page, ct));
    }
    public async Task<Result<IReadOnlyList<DepartmentItem>>> DepartmentOptionsAsync(Guid id, CancellationToken ct)
    {
        var p = await access.CheckAccessAsync(id, cancellationToken: ct);
        if (!p.IsSuccess) return Result<IReadOnlyList<DepartmentItem>>.Failure(p.Error, p.Message);
        return Result<IReadOnlyList<DepartmentItem>>.Success(await read.DepartmentOptionsAsync(id, ct));
    }
    public async Task<Result<LaboratoryDto>> LaboratoryAsync(Guid id, Guid labId, CancellationToken ct)
    {
        var p = await access.CheckAccessAsync(id, cancellationToken: ct);
        if (!p.IsSuccess) return Result<LaboratoryDto>.Failure(p.Error, p.Message);
        var l = await repos.Laboratories.GetByIdAsync(id, labId, ct);
        return l is null ? Result<LaboratoryDto>.Failure(ErrorCode.NotFound, "Laboratory not found.") : Result<LaboratoryDto>.Success(Map(l));
    }
    public async Task<Result<LaboratoryDto>> SaveLaboratoryAsync(Guid id, Guid? labId, CreateLaboratoryRequest request, CancellationToken ct)
    {
        if (!labId.HasValue) return await laboratoryService.CreateAsync(id, request, ct);
        var p = await access.CheckAccessAsync(id, true, ct);
        if (!p.IsSuccess) return Result<LaboratoryDto>.Failure(p.Error, p.Message);
        var l = await repos.Laboratories.GetByIdAsync(id, labId.Value, ct);
        if (l is null) return Result<LaboratoryDto>.Failure(ErrorCode.NotFound, "Laboratory not found.");
        var name = request.Name?.Trim() ?? "";
        var code = request.Code?.Trim().ToUpperInvariant() ?? "";
        if (name.Length is < 1 or > 200 || code.Length is < 1 or > 50 || request.Capacity is <= 0 || request.DepartmentId == Guid.Empty || request.Description?.Length > 2000 || request.Building?.Length > 150 || request.RoomNumber?.Length > 50)
            return Result<LaboratoryDto>.Failure(ErrorCode.Validation, "Check the laboratory details.");
        if (request.DepartmentId is Guid deptId)
        {
            var dept = await repos.Departments.GetByIdAsync(id, deptId, ct);
            if (dept is null || !dept.IsActive) return Result<LaboratoryDto>.Failure(ErrorCode.NotFound, "Select an active department.");
        }
        var duplicate = await repos.Laboratories.GetByCodeAsync(id, code, ct);
        if (duplicate is not null && duplicate.Id != l.Id) return Result<LaboratoryDto>.Failure(ErrorCode.Conflict, "That laboratory code already exists.");
        l.Rename(name, code, request.DepartmentId);
        l.UpdateDetails(request.Description?.Trim(), request.Building?.Trim(), request.RoomNumber?.Trim(), request.Capacity);
        await repos.SaveChangesAsync(ct);
        return Result<LaboratoryDto>.Success(Map(l));
    }
    public async Task<Result<GuidBox>> SetLabStatusAsync(Guid id, Guid labId, bool active, CancellationToken ct)
    {
        var p = await access.CheckAccessAsync(id, true, ct);
        if (!p.IsSuccess) return Result<GuidBox>.Failure(p.Error, p.Message);
        var l = await repos.Laboratories.GetByIdAsync(id, labId, ct);
        if (l is null) return Result<GuidBox>.Failure(ErrorCode.NotFound, "Laboratory not found.");
        if (active) l.Activate(); else l.Deactivate();
        await repos.SaveChangesAsync(ct);
        return Result<GuidBox>.Success(new(l.Id));
    }
    public async Task<Result<GuidBox>> SaveDepartmentAsync(Guid id, Guid? departmentId, string name, string? description, CancellationToken ct)
    {
        var p = await access.CheckAccessAsync(id, true, ct);
        if (!p.IsSuccess) return Result<GuidBox>.Failure(p.Error, p.Message);
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150 || description?.Length > 1000)
            return Result<GuidBox>.Failure(ErrorCode.Validation, "Check department details.");
        var duplicate = await repos.Departments.GetByNameAsync(id, name.Trim(), ct);
        if (duplicate is not null && duplicate.Id != departmentId) return Result<GuidBox>.Failure(ErrorCode.Conflict, "A department with this name already exists.");
        Department? d;
        if (departmentId is Guid existingId)
        {
            d = await repos.Departments.GetByIdAsync(id, existingId, ct);
            if (d is null) return Result<GuidBox>.Failure(ErrorCode.NotFound, "Department not found.");
            d.Rename(name, description);
        }
        else { d = new Department(id, name, description?.Trim()); repos.Departments.Add(id, d); }
        await repos.SaveChangesAsync(ct);
        return Result<GuidBox>.Success(new(d.Id));
    }
    public async Task<Result<MemberPage>> MembersAsync(Guid id, int page, CancellationToken ct)
    {
        var p = await access.CheckAccessAsync(id, cancellationToken: ct);
        if (!p.IsSuccess) return Result<MemberPage>.Failure(p.Error, p.Message);
        if (p.Value!.Role != OrganizationRole.OrganizationAdmin) return Result<MemberPage>.Failure(ErrorCode.Forbidden, "Organization administrator access required.");
        return Result<MemberPage>.Success(await read.MembersAsync(id, page, ct));
    }
    public async Task<Result<GuidBox>> SetMemberStatusAsync(Guid id, Guid memberId, bool active, CancellationToken ct)
    {
        var p = await access.CheckAccessAsync(id, cancellationToken: ct);
        if (!p.IsSuccess) return Result<GuidBox>.Failure(p.Error, p.Message);
        if (p.Value!.Role != OrganizationRole.OrganizationAdmin) return Result<GuidBox>.Failure(ErrorCode.Forbidden, "Organization administrator access required.");
        var member = await repos.OrganizationMembers.GetByIdAsync(id, memberId, ct);
        if (member is null) return Result<GuidBox>.Failure(ErrorCode.NotFound, "Member not found.");
        if (member.Role == OrganizationRole.OrganizationAdmin) return Result<GuidBox>.Failure(ErrorCode.Forbidden, "Administrator memberships cannot be changed here.");
        if (active) member.Activate(); else member.Deactivate();
        await repos.SaveChangesAsync(ct);
        return Result<GuidBox>.Success(new(member.Id));
    }
    private static string CleanSearch(string? s) => (s ?? "").Trim()[..Math.Min((s ?? "").Trim().Length, 100)];
    private static LaboratoryDto Map(Laboratory l) => new(l.Id, l.OrganizationId, l.DepartmentId, l.Name, l.Code, l.Description, l.Building, l.RoomNumber, l.Capacity, l.IsActive, l.CreatedAt);
    public sealed record GuidBox(Guid Id);
}
