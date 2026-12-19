using LabSphere.Application.Common;
using LabSphere.Application.DTOs.Organizations;
using LabSphere.Application.Interfaces;
using LabSphere.Application.Repositories;

namespace LabSphere.Application.Services;

public class OrganizationService : IOrganizationService
{
    private readonly IRepositoryWrapper _repository;

    private readonly ICurrentUserService _currentUser;

    public OrganizationService(
        IRepositoryWrapper repository,
        ICurrentUserService currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<OrganizationDto>>>
        GetMyOrganizationsAsync(
            CancellationToken cancellationToken = default)
    {
        var userId = await _currentUser
            .GetActiveUserIdAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Result<IReadOnlyList<OrganizationDto>>
                .Failure(
                    ErrorCode.Unauthenticated,
                    "An active, verified account is required.");
        }

        var organizations = await _repository
            .Organizations
            .GetForUserAsync(
                userId,
                cancellationToken);

        IReadOnlyList<OrganizationDto> result =
            organizations.Select(organization =>
                new OrganizationDto(
                    organization.Id,
                    organization.Name,
                    organization.Type,
                    organization.Country,
                    organization.LogoUrl,
                    organization.IsActive))
            .ToList();

        return Result<IReadOnlyList<OrganizationDto>>
            .Success(result);
    }
}