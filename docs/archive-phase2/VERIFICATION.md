# Phase 2 acceptance checklist

## Automated tests

From the solution directory, run `dotnet restore`, `dotnet build`, then `dotnet test`. The existing organization and authorization tests have been retained. Added facility/audit unit tests and SQL Server model integration tests check the composite department relationship, tenant-specific code uniqueness and separate Identity mapping. The model tests do not connect to SQL Server. Actual SQL Server and MVC runtime integration testing is still required.

## Manual acceptance (local test data only)

| Area | Test | Expected |
|---|---|---|
| Startup | Apply both existing migrations; disable stale seed settings; start HTTPS | Landing loads without exceptions |
| Responsive | 360, 768, 1280 and 1440px | No whole-page horizontal overflow; wide tables scroll inside their container |
| Theme | Toggle and refresh | Theme persists; no broken icon or text contrast |
| Login | Valid verified account | Workspace list appears |
| Login | Invalid password / unverified account | Generic unsuccessful sign-in; repeated attempts trigger Identity lockout/rate limit |
| Registration | Valid new account; open DevMail message; confirm email | Login allowed after verification |
| Recovery | Request reset; follow DevMail link; change password | Old password fails; new password works; old sessions are rejected |
| CSRF | POST without antiforgery token | Rejected |
| Return URL | Login using external returnUrl | Stays within LabSphere |
| Workspace | Create a workspace | Organization and admin membership created together |
| Tenant isolation | Open tenant B facility URL while only a member of tenant A | Forbidden, or not found when a mismatched facility ID is used |
| Roles | Add ordinary researcher; log in as them | View permitted, laboratory write requests forbidden |
| Facility | Create, edit, filter, deactivate/reactivate | DB changes persist; dashboard counts change |
| Duplicate | Create same normalized code in same tenant | Friendly duplicate error; same code in a different tenant is allowed |
| Department | Create/edit department; try a department ID from another tenant | Correct records saved; cross-tenant relationship rejected |
| Membership | Suspend ordinary member in organization A | Member cannot enter A; other memberships unaffected |
| Platform | Non-admin visits /Admin | Forbidden |
| Platform | SuperAdmin suspends ordinary account | New sign-ins fail and existing authenticated cookie is rejected on next request |
| Organization | Deactivate workspace | It disappears from active workspace list and protected operations are denied |
| Audit | Create/edit a laboratory through MVC | CreatedBy/UpdatedBy and timestamps persisted |
| Security | Check production configuration, logs and secrets | No credential literals, token logs, or public email pickup files |

## Before any production deployment

Add automated integration tests against a disposable SQL Server database and full MVC host (including CSRF and cookie assertions), perform cross-tenant read/write security testing, assess race conditions around permission changes, add immutable audit events and optimistic concurrency for critical records, test SMTP and token key persistence, verify accessibility with assistive technology, and establish a recovery plan. No real laboratory data should be used in this development release.
