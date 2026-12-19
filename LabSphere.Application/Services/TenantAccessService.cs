using LabSphere.Application.Common;
using LabSphere.Application.Interfaces;
using LabSphere.Application.Repositories;
using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;

namespace LabSphere.Application.Services;

public class TenantAccessService : ITenantAccessService
{
    private readonly ICurrentUserService _currentUser;

    private readonly IOrganizationMemberRepository _members;

    public TenantAccessService(
        ICurrentUserService currentUser,
        IOrganizationMemberRepository members)
    {
        _currentUser = currentUser;
        _members = members;
    }

    public async Task<Result<OrganizationMember>>
        CheckAccessAsync(
            Guid organizationId,
            bool requireManagement = false,
            CancellationToken cancellationToken = default)
    {
        // Validate the organization identifier.

        if (organizationId == Guid.Empty)
        {
            return Result<OrganizationMember>.Failure(
                ErrorCode.Validation,
                "Organization ID is required.");
        }

        // Retrieve the authenticated user.

        var userId = await _currentUser
            .GetActiveUserIdAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Result<OrganizationMember>.Failure(
                ErrorCode.Unauthenticated,
                "An active, verified account is required.");
        }

        // Verify active organization membership.

        bool isActiveMember = await _members
            .IsActiveMemberAsync(
                organizationId,
                userId,
                cancellationToken);

        if (!isActiveMember)
        {
            return Result<OrganizationMember>.Failure(
                ErrorCode.Forbidden,
                "You do not have access to this organization.");
        }

        // Retrieve the member and organization role.

        var member = await _members.GetByUserIdAsync(
            organizationId,
            userId,
            cancellationToken);

        if (member is null ||
            !member.IsActive ||
            !Enum.IsDefined(member.Role))
        {
            return Result<OrganizationMember>.Failure(
                ErrorCode.Forbidden,
                "Organization membership is invalid.");
        }

        // Check management permissions.

        if (requireManagement &&
            member.Role != OrganizationRole.OrganizationAdmin &&
            member.Role != OrganizationRole.LabManager)
        {
            return Result<OrganizationMember>.Failure(
                ErrorCode.Forbidden,
                "You do not have management permissions.");
        }

        return Result<OrganizationMember>.Success(member);
    }
}