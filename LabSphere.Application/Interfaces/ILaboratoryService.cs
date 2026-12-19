using LabSphere.Application.Common;
using LabSphere.Application.DTOs.Laboratories;

namespace LabSphere.Application.Interfaces;

public interface ILaboratoryService
{
    Task<Result<LaboratoryDto>> CreateAsync(
        Guid organizationId,
        CreateLaboratoryRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<LaboratoryDto>>> GetPageAsync(
        Guid organizationId,
        int skip = 0,
        int take = 50,
        CancellationToken cancellationToken = default);
}