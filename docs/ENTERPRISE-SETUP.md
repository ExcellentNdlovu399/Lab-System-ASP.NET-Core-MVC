# Upgrade and local setup — 4.1

1. Extract to a new folder and retain the previous source. Back up both SQL Server databases and test the backups. Open LabSphere.slnx with the .NET 10 SDK installed. Set LabSphere.Web as startup. Keep the existing connection strings and User Secrets (never copy passwords into source). Disable SeedSettings:Enabled for the upgrade. Rotate previously shared credentials.
2. From solution root run `dotnet restore`, `dotnet build`, `dotnet test`. Any failure blocks further use. Do not disable package auditing for release. Use `dotnet list package --vulnerable --include-transitive` once the network is available.
3. Package Manager Console:

```powershell
Get-Migration -Context AppDbContext -Project LabSphere.Infrastructure -StartupProject LabSphere.Web -Args '--environment Development'
Get-Migration -Context AppIdentityDbContext -Project LabSphere.Infrastructure -StartupProject LabSphere.Web -Args '--environment Development'
```

The uploaded migration IDs are 20261202153901_InitialApplication, 20261209020212_IntelligentResearch and 20261202154159_InitialIdentity. They are preserved. This update uses existing Identity role/claim tables and application columns, so no additional migration is expected. If history differs or objects already exist without matching migration entries, stop and reconcile before any update. If the matching migrations are pending, review and apply the existing migrations with:

```powershell
Update-Database -Context AppDbContext -Project LabSphere.Infrastructure -StartupProject LabSphere.Web -Args '--environment Development'
Update-Database -Context AppIdentityDbContext -Project LabSphere.Infrastructure -StartupProject LabSphere.Web -Args '--environment Development'
```

Do not run Add-Migration, delete a database, or edit migration history to bypass an error. Setup-Database.ps1 is an optional local script that asks for confirmation before updating.

4. Keep existing SuperAdmin. If no platform admin exists, use the existing development-only SeedSettings configuration with your chosen email and strong password, `Enabled:true`, `CreateDemoData:false`, `CreateOperationalDemo:false`; start once and disable it again. Do not bootstrap a tenant using the platform account. Start with Ctrl+F5, or `dotnet run --project LabSphere.Web --launch-profile https` from the solution root.
5. Sign in as SuperAdmin. Platform administration provisions a separate institutional administrator account. An activation link is delivered to the account's inbox, or to `%LOCALAPPDATA%\LabSphere\DevMail` in development when Mail:Host is empty. Recipient sets a password and confirms email through that link. Use another browser profile or sign out before activating/signing in as the new admin. That admin can create one organization, then provision organization users from Team. Ordinary users cannot self-register or onboard a new organization. Role and membership determine access. Never share activation links.
6. Existing self-registered users are not deleted, but login requires a ManagedUser entitlement or SuperAdmin role. Platform administration can approve a legacy verified administrator with one active administrator membership after independent ownership review. That administrator can authorize eligible legacy members from Team. Users without memberships or with complex memberships require manual reconciliation by authorized operators; use a new account if appropriate. The old demo workspace might only have a SuperAdmin membership; it is intentionally inaccessible through the tenant UI to that account. Do not elevate it to bypass isolation. Establish a distinct legitimate organization admin, or perform a reviewed ownership transfer offline. Do not erase existing records.
7. For SMTP configure Mail:Host, Port, Username, Password, From and PublicOrigin in User Secrets. The public origin must correspond to a reachable trusted HTTPS host; localhost links only work on the host computer. Gmail requires an eligible account with an App Password. Production email delivery must be tested; configure SPF/DKIM/DMARC with the chosen provider. Mail failures are surfaced to provisioning admins; resend activation is available. Do not distribute DevMail files.

## AI
For the current 4.2 Research Workspace, use [AI-4.2-UPGRADE.md](AI-4.2-UPGRADE.md). The 4.1 AI configuration and attachment limits have been superseded. All other enterprise access, identity and migration guidance above still applies.
