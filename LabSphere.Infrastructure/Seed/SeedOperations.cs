using LabSphere.Application.Operations;
using LabSphere.Domain.Entities;
using LabSphere.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
namespace LabSphere.Infrastructure.Seed;
// Only invoked by the development initializer with an explicit opt-in.
public static class SeedOperations
{
    public static async Task InitializeAsync(AppDbContext db,string adminId)
    {
        var org=await db.Organizations.SingleOrDefaultAsync(x=>x.Name=="LabSphere Research Institute (Demo)");
        if(org is null||!await db.OrganizationMembers.AnyAsync(x=>x.OrganizationId==org.Id&&x.UserId==adminId&&x.IsActive&&x.Role==LabSphere.Domain.Enums.OrganizationRole.OrganizationAdmin))return;
        if(await db.OperationRecords.AnyAsync(x=>x.OrganizationId==org.Id))return;
        var lab=await db.Laboratories.Where(x=>x.OrganizationId==org.Id&&x.IsActive).OrderBy(x=>x.Code).FirstOrDefaultAsync();
        if(lab is null)return;
        OperationRecord Make(string kind,string code,string title,string? reference=null,string? spec=null,string? location=null,string? notes=null,Guid? related=null,DateTimeOffset? due=null,decimal? qty=null,string? unit=null,decimal? threshold=null,string? status=null,DateTimeOffset? end=null)
        {
            var r=new OperationRecord(org.Id,kind,code,title,adminId){LaboratoryId=lab.Id,Reference=reference,Specification=spec,Location=location,Notes=notes,RelatedId=related,DueAt=due,Quantity=qty,Unit=unit,Threshold=threshold,Status=status??Modules.Find(kind)!.States[0],EndAt=end};
            db.OperationRecords.Add(r);db.OperationEvents.Add(new(org.Id,r.Id,adminId,"Demo registration","Fictional demonstration record; verify all values before real use.",kind=="containers"?qty:null,kind=="containers"?qty:null));return r;
        }
        var now=DateTimeOffset.UtcNow;
        var nacl=Make("chemicals","CHE-0001","Sodium chloride","7647-14-5","NaCl · 58.44 g/mol","See supplier SDS","Demonstration catalogue entry.");
        var ethanol=Make("chemicals","CHE-0002","Ethanol","64-17-5","C2H6O · 46.07 g/mol","See supplier SDS","Verify supplier documentation before handling.");
        var water=Make("chemicals","CHE-0003","Deionized water",null,"H2O","Reagent storage");
        Make("containers","CON-0001","Sodium chloride · lot A17","LOT-A17","Reagent grade","Cabinet A / Shelf 2","Fictional stock",nacl.Id,now.AddDays(120),500,"g",100);
        Make("containers","CON-0002","Ethanol · lot B03","LOT-B03","Verify actual grade","Approved storage location","Fictional stock",ethanol.Id,now.AddDays(12),75,"mL",100);
        Make("containers","CON-0003","Deionized water · batch C09","LOT-C09","Laboratory water","Bench B","Fictional stock",water.Id,now.AddDays(80),2000,"mL",500);
        var instrument=Make("equipment","EQ-0001","UV–Vis spectrophotometer","DEMO-SN-01","Example model","Instrument room A","Manual to be provided",due:now.AddDays(9));
        Make("equipment","EQ-0002","Analytical balance","DEMO-SN-02","Example model","Balance room",due:now.AddDays(60));
        Make("equipment","EQ-0003","pH meter","DEMO-SN-03","Example model","Wet chemistry bench",status:"Maintenance");
        Make("bookings","BK-0001","Spectrophotometer reservation","Demo analysis","Training team","Instrument room A",related:instrument.Id,due:now.AddDays(2),end:now.AddDays(2).AddHours(1));
        Make("maintenance","MT-0001","Calibration review","CAL-DEMO-01","Service team",related:instrument.Id,due:now.AddDays(9));
        var project=Make("projects","PR-0001","Water quality monitoring","DEMO-R01","Research team","Environmental chemistry",due:now.AddDays(60),status:"In progress");
        var experiment=Make("experiments","EXP-0001","Water sample characterization","Training hypothesis","Demonstration method","Wet chemistry","Example notebook entry — no validated results.",project.Id,now.AddDays(7),status:"In progress");
        Make("reactions","RX-0001","Neutralization record","HCl + NaOH → NaCl + H2O","Documentation exercise",related:experiment.Id);
        Make("tasks","TASK-0001","Review instrument documentation","Training team","Normal",related:project.Id,due:now.AddDays(4));
        var sample=Make("samples","SMP-0001","Training water sample","DEMO-W01","Water","Sample storage","Fictional sample; not a real analytical result.",due:now.AddDays(3),status:"In testing");
        Make("tests","TEST-0001","Water sample screening","DEMO-METHOD","Demonstration","Bench 1","Awaiting measured results.",sample.Id,now.AddDays(2));
        Make("risks","RISK-0001","Instrument area review","Training assessment","Not rated","Instrument room","Review with qualified safety personnel.",due:now.AddDays(14));
        Make("incidents","INC-0001","Training incident follow-up","Simulation","Not rated","Training area","Fictional example only.",due:now.AddDays(5));
        Make("waste","WST-0001","Training waste register","DEMO-WASTE","Classification pending","Designated holding area","Fictional record; follow approved procedures.",due:now.AddDays(14),qty:1,unit:"piece");
        Make("quality","QA-0001","Review sample documentation","DEMO-CAPA","Normal","Sample registry","Fictional quality record.",due:now.AddDays(10));
        Make("documents","DOC-0001","Sample documentation template","SOP-DEMO","0.1","Training","Draft example; not an approved SOP.",due:now.AddDays(30));
        var supplier=Make("suppliers","SUP-0001","Example scientific supplier","supplier@example.com","Fictional contact","Not a real supplier");
        Make("purchases","PO-0001","Reagent replenishment request","DEMO-PO","ZAR","Receiving area","Training purchase request.",supplier.Id,now.AddDays(14),qty:1200,unit:"ZAR");
        await db.SaveChangesAsync();
    }
}
