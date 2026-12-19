namespace LabSphere.Application.Interfaces;

public interface IAccountDirectory
{
    Task<string?> FindVerifiedActiveUserIdAsync(string email);
}
