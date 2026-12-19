using LabSphere.Application.Common;
using LabSphere.Application.DTOs.Laboratories;
using LabSphere.Application.Interfaces;
using LabSphere.Application.Repositories;
using LabSphere.Domain.Entities;

namespace LabSphere.Application.Services;

public class LaboratoryService : ILaboratoryService
{
    private readonly IRepositoryWrapper _repository;

    private readonly ITenantAccessService _tenantAccess;

    public LaboratoryService(
        IRepositoryWrapper repository,
        ITenantAccessService tenantAccess)
    {
        _repository = repository;
        _tenantAccess = tenantAccess;
    }

    public async Task<Result<LaboratoryDto>> CreateAsync(
        Guid organizationId,
        CreateLaboratoryRequest request,
        CancellationToken cancellationToken = default)
    {
        // Step 1: Check permissions.

        var access = await _tenantAccess.CheckAccessAsync(
            organizationId,
            requireManagement: true,
            cancellationToken: cancellationToken);

        if (!access.IsSuccess)
        {
            return Result<LaboratoryDto>.Failure(
                access.Error,
                access.Message);
        }

        // Step 2: Validate the request.

        if (request is null)
        {
            return Result<LaboratoryDto>.Failure(
                ErrorCode.Validation,
                "Laboratory information is required.");
        }

        string name = request.Name?.Trim() ?? string.Empty;

        string code = request.Code?
            .Trim()
            .ToUpperInvariant() ?? string.Empty;

        if (name.Length == 0 || name.Length > 200)
        {
            return Result<LaboratoryDto>.Failure(
                ErrorCode.Validation,
                "Name must contain between 1 and 200 characters.");
        }

        if (code.Length == 0 || code.Length > 50)
        {
            return Result<LaboratoryDto>.Failure(
                ErrorCode.Validation,
                "Code must contain between 1 and 50 characters.");
        }

        if (request.Capacity.HasValue &&
            request.Capacity.Value <= 0)
        {
            return Result<LaboratoryDto>.Failure(
                ErrorCode.Validation,
                "Capacity must be greater than zero.");
        }

        if (request.Description?.Length > 2000 ||
            request.Building?.Length > 150 ||
            request.RoomNumber?.Length > 50)
        {
            return Result<LaboratoryDto>.Failure(
                ErrorCode.Validation,
                "One or more fields exceed the allowed length.");
        }

        if (request.DepartmentId == Guid.Empty)
        {
            return Result<LaboratoryDto>.Failure(
                ErrorCode.Validation,
                "Invalid department ID.");
        }

        // Step 3: Validate the selected department.

        if (request.DepartmentId.HasValue)
        {
            var department = await _repository.Departments
                .GetByIdAsync(
                    organizationId,
                    request.DepartmentId.Value,
                    cancellationToken);

            if (department is null || !department.IsActive)
            {
                return Result<LaboratoryDto>.Failure(
                    ErrorCode.NotFound,
                    "The selected department is unavailable.");
            }
        }

        // Step 4: Check for duplicate laboratory codes.

        var existingLaboratory = await _repository
            .Laboratories
            .GetByCodeAsync(
                organizationId,
                code,
                cancellationToken);

        if (existingLaboratory is not null)
        {
            return Result<LaboratoryDto>.Failure(
                ErrorCode.Conflict,
                "A laboratory with this code already exists.");
        }

        // Step 5: Create the Domain entity.

        var laboratory = new Laboratory(
            organizationId,
            name,
            code,
            request.DepartmentId);

        laboratory.UpdateDetails(
            request.Description?.Trim(),
            request.Building?.Trim(),
            request.RoomNumber?.Trim(),
            request.Capacity);

        // Step 6: Register and save the entity.

        _repository.Laboratories.Add(
            organizationId,
            laboratory);

        await _repository.SaveChangesAsync(
            cancellationToken);

        // Step 7: Return the result.

        return Result<LaboratoryDto>.Success(
            MapToDto(laboratory),
            "Laboratory created successfully.");
    }

    public async Task<Result<IReadOnlyList<LaboratoryDto>>>
        GetPageAsync(
            Guid organizationId,
            int skip = 0,
            int take = 50,
            CancellationToken cancellationToken = default)
    {
        // Verify membership.

        var access = await _tenantAccess.CheckAccessAsync(
            organizationId,
            requireManagement: false,
            cancellationToken: cancellationToken);

        if (!access.IsSuccess)
        {
            return Result<IReadOnlyList<LaboratoryDto>>
                .Failure(
                    access.Error,
                    access.Message);
        }

        // Validate pagination.

        if (skip < 0 || take < 1 || take > 100)
        {
            return Result<IReadOnlyList<LaboratoryDto>>
                .Failure(
                    ErrorCode.Validation,
                    "Invalid pagination parameters.");
        }

        // Retrieve laboratories.

        var laboratories = await _repository
            .Laboratories
            .GetPageAsync(
                organizationId,
                skip,
                take,
                cancellationToken);

        IReadOnlyList<LaboratoryDto> result =
            laboratories.Select(MapToDto).ToList();

        return Result<IReadOnlyList<LaboratoryDto>>
            .Success(result);
    }

    private static LaboratoryDto MapToDto(
        Laboratory laboratory)
    {
        return new LaboratoryDto(
            laboratory.Id,
            laboratory.OrganizationId,
            laboratory.DepartmentId,
            laboratory.Name,
            laboratory.Code,
            laboratory.Description,
            laboratory.Building,
            laboratory.RoomNumber,
            laboratory.Capacity,
            laboratory.IsActive,
            laboratory.CreatedAt);
    }
}