using System.ComponentModel.DataAnnotations;
using LabSphere.Domain.Enums;
namespace LabSphere.Web.ViewModels;
public sealed class ProvisionModel
{
    [Required,StringLength(100)] public string FirstName {get;set;}="";
    [Required,StringLength(100)] public string LastName {get;set;}="";
    [Required,EmailAddress,StringLength(256)] public string Email {get;set;}="";
    [EnumDataType(typeof(OrganizationRole))] public OrganizationRole Role {get;set;}=OrganizationRole.Researcher;
}
