using LabSphere.Domain.Enums;
namespace LabSphere.Application.Operations;
public sealed record Module(string Key, string Name, string Singular, string Group, string Icon, string Description,
    string Reference, string Specification, string Location, string Notes, string Outcome, string? Related, string? Due, string? End, string? Quantity, string[] States, OrganizationRole[] Writers)
{
    public bool CanWrite(OrganizationRole role) => CanRead(role) && (role is OrganizationRole.OrganizationAdmin or OrganizationRole.LabManager || Writers.Contains(role));
    public bool CanRead(OrganizationRole role) => role switch
    {
        OrganizationRole.OrganizationAdmin or OrganizationRole.LabManager or OrganizationRole.Auditor => true,
        OrganizationRole.Supervisor => Key is "chemicals" or "containers" or "equipment" or "bookings" or "maintenance" or "projects" or "experiments" or "reactions" or "tasks" or "samples" or "tests" or "risks" or "incidents" or "quality" or "documents",
        OrganizationRole.Researcher => Key is "chemicals" or "containers" or "equipment" or "bookings" or "projects" or "experiments" or "reactions" or "tasks" or "samples" or "tests" or "risks" or "incidents" or "documents" or "purchases",
        OrganizationRole.LabTechnician => Key is "chemicals" or "containers" or "equipment" or "bookings" or "maintenance" or "experiments" or "reactions" or "tasks" or "samples" or "tests" or "risks" or "incidents" or "waste" or "quality" or "documents" or "purchases",
        OrganizationRole.SafetyOfficer => Key is "chemicals" or "containers" or "equipment" or "maintenance" or "risks" or "incidents" or "waste" or "quality" or "documents" or "tasks",
        OrganizationRole.InventoryManager => Key is "chemicals" or "containers" or "suppliers" or "purchases" or "waste" or "tasks" or "documents",
        OrganizationRole.Student => Key is "chemicals" or "equipment" or "bookings" or "experiments" or "reactions" or "tasks" or "incidents" or "documents",
        _ => false
    };
    public bool OwnerOnly(OrganizationRole role) => role switch
    {
        OrganizationRole.Student => Key is not ("chemicals" or "equipment" or "documents"),
        OrganizationRole.Researcher => Key is "projects" or "experiments" or "reactions" or "tasks" or "bookings" or "purchases" or "samples" or "tests" or "incidents",
        _ => false
    };
    public bool Reviewable => Key is "experiments" or "tests" or "quality" or "purchases" or "documents";
    public bool CanReview(OrganizationRole role) => CanRead(role) && (((Key is "experiments" or "tests") && role == OrganizationRole.Supervisor) || ((Key is "quality" or "documents") && role == OrganizationRole.SafetyOfficer) || (Key == "purchases" && (role is OrganizationRole.OrganizationAdmin or OrganizationRole.InventoryManager)));
}
public static class Modules
{
    private static OrganizationRole[] R(params OrganizationRole[] r) => r;
    private static readonly OrganizationRole I=OrganizationRole.InventoryManager, T=OrganizationRole.LabTechnician, S=OrganizationRole.Supervisor, E=OrganizationRole.Researcher, F=OrganizationRole.SafetyOfficer, U=OrganizationRole.Student;
    public static readonly Module[] All = [
        new("chemicals","Chemical catalogue","chemical","Inventory","flask","Substances, identifiers and verified hazard information.","CAS number","Formula / molecular mass","GHS hazards / storage class","Supplier SDS reference and handling notes","Purity / grade",null,null,null,null,["Active","Archived"],R(I,T)),
        new("containers","Chemical containers","container","Inventory","flask","Individual reagent lots, balances and expiry alerts.","Batch / lot number","Concentration / purity","Cabinet / shelf","Supplier and receipt notes","Disposal / handling notes","chemicals","Expiry date (UTC)",null,"Initial quantity",["Available","Quarantined","Disposed"],R(I,T)),
        new("suppliers","Suppliers","supplier","Inventory","building","Approved supplier directory and contact details.","Contact email","Contact person","Address","Products and terms","Qualification notes",null,null,null,null,["Active","Inactive"],R(I)),
        new("purchases","Procurement","purchase request","Inventory","layers","Request, review, order and receive supplies.","Item / order reference","Currency / specification","Delivery location","Business justification","Approval / receipt notes","suppliers","Expected delivery (UTC)",null,"Estimated cost",["Draft","Submitted","Approved","Revision required","Ordered","Received","Cancelled"],R(I,T,E)),
        new("equipment","Equipment","instrument","Facilities","microscope","Instrument registry, service dates and operating condition.","Serial number","Manufacturer / model","Room / bench","Operating instructions / manual reference","Calibration notes",null,"Next calibration (UTC)",null,null,["Operational","Maintenance","Retired"],R(T)),
        new("bookings","Equipment bookings","booking","Facilities","clock","Reserve instruments with conflict checks.","Purpose / project","Operator","Location / setup","Booking requirements","Completion notes","equipment","Start (UTC)","End (UTC)",null,["Reserved","Completed","Cancelled"],R(T,E,S,U)),
        new("maintenance","Maintenance","service record","Facilities","settings","Calibration, repairs and preventive maintenance.","Service reference","Technician / provider","Location","Work required","Service result / certificate","equipment","Due date (UTC)",null,null,["Scheduled","In progress","Completed","Cancelled"],R(T)),
        new("projects","Research projects","project","Research","layers","Coordinate research objectives and milestones.","Project reference","Principal investigator","Research area","Objectives and scope","Milestones / deliverables",null,"Target date (UTC)",null,null,["Planned","In progress","Completed","Archived"],R(E,S)),
        new("experiments","Electronic lab notebook","experiment","Research","book","Plan, document, submit and review scientific work.","Hypothesis","Method / protocol","Research area","Objective, procedure, observations and raw data","Results, calculations, discussion and conclusion","projects","Target date (UTC)",null,null,["Draft","In progress","Submitted","Approved","Revision required","Archived"],R(E,S,T,U)),
        new("reactions","Reaction records","reaction","Research","atom","Record balanced equations and measured yields.","Balanced equation","Reactants / products","Conditions","Reaction observations and method reference","Theoretical and measured yield / calculation","experiments",null,null,null,["Draft","Recorded","Archived"],R(E,S,T,U)),
        new("tasks","Tasks","task","Research","check","Track work, deadlines and completion.","Assignee / team","Priority","Work area","Task instructions","Completion notes","projects","Due date (UTC)",null,null,["Open","In progress","Completed","Cancelled"],R(E,S,T,U,I,F)),
        new("samples","Sample registry","sample","Testing","flask","Track sample registration, handling and chain of custody.","External sample ID","Sample matrix / type","Storage location","Collection and receipt details","Disposition / custody notes",null,"Hold until (UTC)",null,null,["Received","In testing","Reviewed","Released","Disposed"],R(E,T,S)),
        new("tests","Analytical tests","test","Testing","microscope","Record method, measurements and reviewed results.","Method reference","Analyte / measurement unit","Instrument / bench","Preparation and raw data","Results, uncertainty and acceptance criteria","samples","Due date (UTC)",null,null,["Draft","In progress","Submitted","Approved","Revision required","Archived"],R(E,T,S)),
        new("risks","Risk assessments","assessment","Safety & quality","shield","Document hazards and qualified safety reviews.","Hazard category","Likelihood / severity","Area","Hazards and existing controls","Additional controls / reviewer notes",null,"Review date (UTC)",null,null,["Open","In review","Closed"],R(F,T,E)),
        new("incidents","Safety incidents","incident","Safety & quality","alert","Report incidents and track corrective actions.","Incident category","Severity / impact","Incident location","Description and immediate response","Investigation and corrective actions",null,"Follow-up date (UTC)",null,null,["Open","Investigating","Resolved"],R(F,T,E,S,U)),
        new("waste","Waste register","waste record","Safety & quality","flask","Track waste classification and documented disposal.","Waste reference","Classification","Storage location","Contents and handling documentation","Disposal contractor / manifest","containers","Collection due (UTC)",null,"Quantity",["Stored","Collected","Disposed"],R(F,I,T)),
        new("quality","Quality & deviations","quality record","Safety & quality","shield","Track deviations, CAPA and quality review.","Deviation / CAPA reference","Impact / priority","Process","Investigation and corrective action","Verification and reviewer decision",null,"Due date (UTC)",null,null,["Draft","Submitted","Approved","Revision required","Archived"],R(F,S,T)),
        new("documents","Documents & SOPs","document","Safety & quality","book","Store controlled documents and revision notes.","Document number","Revision","Document category","Summary and revision changes","Review notes",null,"Review date (UTC)",null,null,["Draft","Submitted","Approved","Revision required","Archived"],R(F,S,T))
    ];
    public static Module? Find(string? key) => All.FirstOrDefault(x=>x.Key==key);
}
