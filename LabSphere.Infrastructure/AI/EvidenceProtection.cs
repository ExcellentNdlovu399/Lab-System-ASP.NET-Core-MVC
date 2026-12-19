using Microsoft.AspNetCore.DataProtection;
namespace LabSphere.Infrastructure.AI;

public static class EvidenceProtection
{
    public static IDataProtector ForThread(IDataProtectionProvider protection,Guid organization,string user,Guid thread)=>
        protection.CreateProtector("LabSphere.AI.Evidence.v1").CreateProtector(organization.ToString("N")).CreateProtector(user).CreateProtector(thread.ToString("N"));
}

// Limit concurrent document jobs in a single application host; no unbounded in-memory queue.
public sealed class AiWorkGate
{
    private readonly SemaphoreSlim slots=new(2,2);
    public async Task<bool> EnterAsync(CancellationToken ct)=>await slots.WaitAsync(0,ct);
    public void Exit()=>slots.Release();
}
