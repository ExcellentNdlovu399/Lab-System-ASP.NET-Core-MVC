# Phase 2 rebuild notes

## Preserved
- Seven-project `.slnx`, .NET 10 package references, existing Domain/Identity classes, two database contexts, migrations, repository wrapper, existing services and tests.
- Existing physical project locations and Web UserSecretsId. Existing database records are not included in the source archive or modified by this build process.

## New and revised files
- Application: `DTOs/Workspaces`, `IWorkspaceReadStore`, `IAccountDirectory`, `WorkspaceService`, DI registration.
- Infrastructure: `WorkspaceReadStore`, `AccountDirectory`, `AuditInterceptor`, updated DI and seed transaction, removed hardcoded password literal.
- Web: `AccountController`, `WorkspaceController`, `AdminController`, form models, private development mail delivery, updated startup security and public/authorization routing, responsive Razor views, CSS and SVG assets, theme and interaction scripts.
- Tests: `FacilityTests`, `DatabaseModelTests`.
- API: removed default WeatherForecast sample, retained health endpoint and development OpenAPI.
- Repository hygiene: exclude `.vs`, `bin`, `obj`, databases, secrets and old unused Bootstrap/jQuery assets; no external UI library required.

## Design and implementation choices
- No database schema change is required for Phase 2; all features use current columns and relations.
- Custom CSS instead of Tailwind, no Node build step, no remote font/CDN dependency. System font fallback and local SVG symbols support offline frontend use.
- Tenant-scoped queries and service authorization; new workspace creator becomes organization administrator. No global SuperAdmin bypass in ordinary workspace services. A dedicated platform dashboard controls status only.
- No permanent facility deletion, no self-registration into an existing organization, no privilege escalation through account forms.
- Local dev mail is a private pickup folder; real SMTP is configurable, no provider credentials embedded.
- Account recovery and verification are generic-response flows; no account existence confirmation from public forms. Existing authenticator challenges supported but enrollment is not yet provided.

## Verification status
Static source inspection, JSON/XML and JavaScript syntax checks and browser checks of HTML previews are feasible in the authoring environment. .NET SDK, SQL Server and NuGet network access are unavailable there. The rebuilt source has **not been compiled or executed as ASP.NET Core**, and preview images use static representative data. Run the local acceptance tests before relying on it.
