namespace LabSphere.Application.Interfaces;

public interface ICurrentUserService
{
    Task<string?> GetActiveUserIdAsync(
        CancellationToken cancellationToken = default);
}