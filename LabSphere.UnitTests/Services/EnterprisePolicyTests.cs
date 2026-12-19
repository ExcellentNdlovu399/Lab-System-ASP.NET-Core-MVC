using System.ComponentModel.DataAnnotations;
using System.IO.Compression;
using System.Text;
using LabSphere.Application.Operations;
using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;
using Xunit;
namespace LabSphere.UnitTests.Services;
public sealed class EnterprisePolicyTests
{
    [Fact] public void StudentReadsOwnResearchNotOtherTenantsOrProcurement()
    {
        var org=Guid.NewGuid();var user=new OrganizationMember(org,"student",OrganizationRole.Student);
        var own=new OperationRecord(org,"experiments","E1","Own","student");
        var rows=new[]{own,new OperationRecord(org,"experiments","E2","Peer","other"),new OperationRecord(Guid.NewGuid(),"experiments","E3","Foreign","student"),new OperationRecord(org,"purchases","P1","Cost","student")};
        Assert.Equal(own,Assert.Single(RecordVisibility.Filter(rows.AsQueryable(),user)));
    }
    [Fact] public void StudentOnlySeesApprovedDocuments()
    {
        var org=Guid.NewGuid();var member=new OrganizationMember(org,"student",OrganizationRole.Student);
        var approved=new OperationRecord(org,"documents","D1","Approved","officer"){Status="Approved"};
        var draft=new OperationRecord(org,"documents","D2","Draft","officer"){Status="Draft"};
        Assert.Equal(approved,Assert.Single(RecordVisibility.Filter(new[]{approved,draft}.AsQueryable(),member)));
    }
    [Fact] public void AuditorIsReadOnlyAcrossModules()=>Assert.All(Modules.All,m=>{Assert.True(m.CanRead(OrganizationRole.Auditor));Assert.False(m.CanWrite(OrganizationRole.Auditor));Assert.False(m.CanReview(OrganizationRole.Auditor));});
    [Theory] [InlineData(OrganizationRole.Student,false)] [InlineData(OrganizationRole.Researcher,false)] [InlineData(OrganizationRole.OrganizationAdmin,false)] [InlineData(OrganizationRole.Supervisor,true)] public void ExperimentApprovalRequiresSupervisor(OrganizationRole role,bool allowed)=>Assert.Equal(allowed,Modules.Find("experiments")!.CanReview(role));
    [Theory] [InlineData(-1)] [InlineData(1000000000)] public void InvalidQuantityFailsValidation(int amount)
    {var f=new OperationForm{Title="Sample",Code="S1",Quantity=amount};Assert.False(Validator.TryValidateObject(f,new(f),new List<ValidationResult>(),true));}
    [Theory] [InlineData("payload.exe")] [InlineData("../file.txt")] [InlineData("fake.pdf")] [InlineData("fake.png")] [InlineData("fake.docx")] [InlineData("fake.pptx")]
    public void RejectUnsupportedOrDisguisedFile(string name)=>Assert.False(AttachmentValidation.TryValidate(name,Encoding.UTF8.GetBytes("not a valid file"),4096,out _));
    [Fact] public void ValidUtf8TextAccepted()=>Assert.True(AttachmentValidation.TryValidate("notes.txt",Encoding.UTF8.GetBytes("Observations: 25 °C"),4096,out _));
    [Fact] public void OversizedRejected()=>Assert.False(AttachmentValidation.TryValidate("notes.txt",new byte[4097],4096,out _));
    [Fact] public void RejectOfficeMacroPackage()
    {using var ms=new MemoryStream();using(var z=new ZipArchive(ms,ZipArchiveMode.Create,true)){z.CreateEntry("[Content_Types].xml");z.CreateEntry("word/document.xml");z.CreateEntry("word/vbaProject.bin");}Assert.False(AttachmentValidation.TryValidate("notes.docx",ms.ToArray(),4096,out _));}
}
