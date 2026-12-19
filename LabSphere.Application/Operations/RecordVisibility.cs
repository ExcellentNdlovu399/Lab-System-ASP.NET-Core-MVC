using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;
namespace LabSphere.Application.Operations;
/// <summary>Single visibility predicate for operations, reports, exports and AI.</summary>
public static class RecordVisibility
{
    public static IQueryable<OperationRecord> Filter(IQueryable<OperationRecord> records, OrganizationMember member)
    {
        var allowed=Modules.All.Where(m=>m.CanRead(member.Role)).Select(m=>m.Key).ToArray();
        var own=Modules.All.Where(m=>m.OwnerOnly(member.Role)).Select(m=>m.Key).ToArray();
        var user=member.UserId;
        // Restrict students to approved controlled documents; do not show drafts.
        bool student=member.Role==OrganizationRole.Student;
        return records.Where(r=>r.OrganizationId==member.OrganizationId && allowed.Contains(r.Kind) &&
            (!own.Contains(r.Kind)||r.OwnerId==user) && (!student||r.Kind!="documents"||r.Status=="Approved"));
    }
}
