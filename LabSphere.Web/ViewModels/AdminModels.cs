namespace LabSphere.Web.ViewModels;
public sealed record AdminUser(string Id,string Name,string Email,bool Active,bool Verified);
public sealed record AdminOrganization(Guid Id,string Name,string Type,bool Active);
public sealed record AdminModel(IReadOnlyList<AdminUser> UserItems,IReadOnlyList<AdminOrganization> OrganizationItems,string Search,int Page,int TotalMatches,int Organizations);
