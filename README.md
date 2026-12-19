<div align="center">
  <img src="LabSphere.Web/wwwroot/images/brand.svg" width="90" alt="LabSphere logo" />

<h1>LabSphere</h1>
  <p><strong>Intelligent Laboratory \\\&amp; Research Management Platform</strong></p>
  <p>ASP.NET Core MVC · C# · .NET 10 · Entity Framework Core · SQL Server · AI</p>

<a href="#features">Features</a> ·
<a href="#architecture">Architecture</a> ·
<a href="#getting-started">Getting started</a> ·
<a href="#security-and-privacy">Security</a> ·
<a href="#testing-and-quality">Testing</a>

</div>

\---

## Overview

LabSphere is a multi-tenant laboratory and scientific research management application developed by **Minenhle Excellent Ndlovu** as an EXCELVANTA Technologies product initiative. It brings laboratory operations, research documentation, team collaboration and AI-assisted evidence review into one role-based workspace.

The project combines software engineering and chemistry to address workflows in academic research, teaching laboratories and institutional laboratories. It is an engineering release candidate intended for development and evaluation, not a certified laboratory information system or a validated production deployment.

## Features

|Workspace|Capabilities|
|-|-|
|Inventory|Chemical catalogue, reagent containers and lot records, stock and expiry alerts, suppliers and procurement|
|Facilities|Equipment registry, booking conflict checks, calibration and maintenance records|
|Research|Research projects, electronic laboratory notebook, reaction records, tasks and review workflow|
|Testing|Sample registry, analytical test records and reviewed results|
|Safety \& quality|Risk assessments, incident reporting, waste management, quality deviations and controlled documents/SOPs|
|Administration|Organization onboarding, invitation-only accounts, role-based access and account activation|
|Analytics|Role-scoped workspace dashboards, alerts, operational history and reporting tools|
|Research assistant|Read-only AI chat, document and image evidence, streaming responses and private conversation history|

### Intelligent research workspace

* Administrator-configured Ollama models for local text and vision processing.
* Optional Gemini and OpenAI providers, disabled by default and subject to organization authorization and user consent.
* Upload up to four supported files per request (PDF, DOCX, PPTX, TXT, CSV, PNG and JPEG; 4 MB each, 12 MB total).
* Bounded text extraction and section-based document analysis; up to 60 PDF pages or slides per file and 120,000 extracted characters combined per request.
* Word table and PowerPoint slide extraction, and supported embedded images.
* Optional offline OCR through administrator-installed Tesseract and Poppler.
* Streamed answers, progress feedback, cancellation, Markdown tables and formatted code.
* Optional encrypted retained attachment evidence for follow-up questions.
* No AI permission to modify laboratory records.

AI-generated analysis is a research aid. It must be verified against the original evidence and qualified scientific judgment. Long-document summaries may omit details.

## Architecture

LabSphere uses a layered modular architecture with separate business, application, infrastructure and presentation concerns.

```mermaid
flowchart TB
    Web\\\["LabSphere.Web<br/>MVC, Razor, controllers, UI"]
    App\\\["LabSphere.Application<br/>Use cases, contracts, validation, access policies"]
    Domain\\\["LabSphere.Domain<br/>Entities and business rules"]
    Infra\\\["LabSphere.Infrastructure<br/>EF Core, Identity, repositories, AI"]
    DB\\\[("LabSphereDB")]
    Identity\\\[("LabSphereIdentityDB")]
    AI\\\["Approved AI providers"]
    Mail\\\["SMTP notification service"]

    Web --> App
    Web --> Infra
    App --> Domain
    Infra --> App
    Infra --> Domain
    Infra --> DB
    Infra --> Identity
    Infra --> AI
    Web --> Mail
```

### Solution structure

```text
LabSphere/
├── LabSphere.Domain/            Domain entities and enums
├── LabSphere.Application/       Business use cases, interfaces and DTOs
├── LabSphere.Infrastructure/    Persistence, identity, AI and migrations
├── LabSphere.Web/               ASP.NET Core MVC presentation layer
├── LabSphere.API/               Minimal API scaffold and health endpoint
├── LabSphere.UnitTests/         Unit tests
├── LabSphere.IntegrationTests/  Integration and model tests
├── docs/                       Setup, architecture and verification guidance
├── Setup-Database.ps1           Local database setup helper
└── LabSphere.slnx               Visual Studio solution
```

### Technology stack

|Layer|Technology|
|-|-|
|Backend|C#, ASP.NET Core MVC, .NET 10|
|Frontend|Razor views, HTML, CSS, JavaScript|
|Persistence|Entity Framework Core 10, SQL Server|
|Authentication|ASP.NET Core Identity, cookies, activation tokens|
|AI|Ollama, optional Google Gemini and OpenAI|
|Document processing|PdfPig, Open XML package parsing, optional OCR|
|Testing|xUnit, unit and integration test projects|
|Development|Visual Studio, Git, GitHub|

## Role-based access

|Role|Scope|
|-|-|
|Platform SuperAdmin|Platform account provisioning and organization administration metadata; not private tenant research|
|OrganizationAdmin|Institution onboarding, organization settings and team management|
|LabManager|Authorized laboratory operations and management|
|Supervisor|Research oversight and applicable reviews|
|Researcher|Authorized and ownership-scoped research workflows|
|LabTechnician|Laboratory support and operational records|
|SafetyOfficer|Safety, risk and quality workflows|
|InventoryManager|Inventory, stock and procurement workflows|
|Auditor|Authorized read access|
|Student|Restricted, ownership-scoped research workflows|

Accounts are created by authorized administrators rather than through public self-registration. Effective permissions are enforced by the application, not simply by hiding navigation items.

## Getting started

### Prerequisites

* .NET 10 SDK and a compatible Visual Studio installation, or the .NET CLI.
* SQL Server (SQL Server LocalDB is the supplied Windows development default).
* Git and access to NuGet for restoring packages.
* Ollama and a compatible downloaded model for optional local AI.
* Optional SMTP provider credentials and OCR tools.

### 1\. Clone and build

```powershell
git clone https://github.com/ExcellentNdlovu399/Lab-System-ASP.NET-Core-MVC.git
cd Lab-System-ASP.NET-Core-MVC
dotnet restore
dotnet tool restore
dotnet build
dotnet test
```

### 2\. Configure and initialize the databases

The supplied configuration uses two SQL Server databases:

|Database|Purpose|
|-|-|
|LabSphereDB|Organizations, membership, laboratory records and research conversations|
|LabSphereIdentityDB|ASP.NET Core Identity accounts, roles and authentication data|

For local development, review the supplied connection strings and use Visual Studio **LabSphere.Web → Manage User Secrets** for any private settings.

Before applying migrations to an existing database, back it up and reconcile its migration history with the supplied migration files. Do not delete databases or create duplicate initial migrations to bypass an error.

The included local setup helper restores tools, lists migration histories and requests explicit confirmation before updating both databases:

```powershell
.\\\\Setup-Database.ps1
```

Follow the [enterprise setup guide](docs/ENTERPRISE-SETUP.md) to provision your first platform administrator, configure activation emails and onboard an organization. There are no published administrator credentials. Development seeding must be explicitly enabled with your own private credentials and disabled again after setup.

### 3\. Run the MVC application

Open `LabSphere.slnx` and set **LabSphere.Web** as the startup project, or run:

```powershell
dotnet run --project LabSphere.Web --launch-profile https
```

The supplied HTTPS development profile uses `https://localhost:7182`. Use the actual address printed by the running application.

### 4\. Configure AI (optional)

```powershell
ollama pull llama3.2:3b
ollama pull qwen2.5vl:3b
ollama list
```

Configure the permitted text and vision models in User Secrets. Read the [intelligent research workspace upgrade guide](docs/AI-4.2-UPGRADE.md) for exact model, OCR, external-consent and retention settings.

### 5\. Configure email (optional)

For development, account notifications can be written to a private local pickup directory. Authenticated TLS SMTP can be configured for delivery to real email inboxes. Keep SMTP credentials in User Secrets or another approved secret store. Activation links must point to the correct application origin. See the [enterprise setup guide](docs/ENTERPRISE-SETUP.md).

## Security and privacy

* Tenant-scoped authorization with role and ownership checks.
* Administrator-controlled account provisioning and email activation.
* ASP.NET Core Identity password hashing, lockout and optional authenticator MFA.
* Antiforgery protection, input validation and bounded attachment processing.
* Private AI conversations and opt-in protected retained evidence.
* Explicit consent and tenant opt-in for external AI services.
* Operational actor/time records and controlled research review workflows.
* Credentials and personal or institutional research data must never be committed to this repository.

Application authorization is not physical database isolation: privileged database or server operators remain trusted. The project does not claim regulatory compliance, independent penetration testing or production-grade tamper-evident auditing.

## Testing and quality

```powershell
dotnet test
```

The source includes automated tests and an acceptance checklist covering model behavior, authorization policies, evidence limits, document extraction, streaming completion and retained-evidence protection.

Review [4.2 verification evidence](docs/TEST-EVIDENCE-4.2.md) and the [acceptance test plan](docs/AI-4.2-UPGRADE.md) before any pilot. The published candidate has not been independently verified for complete .NET build, runtime, live-provider, accessibility or institutional acceptance in the authoring environment. Run the tests on your development machine and record the results rather than assuming that the presence of tests means they passed.



\### Latest verification results



| Verification | Result |

|---|---|

| Application build | Passed |

| Automated tests | 59/59 passed |

| SQL Server integration | Passed |

| NuGet vulnerability scan | No known vulnerable packages reported |



Last verified: 20 December 2026.

## Roadmap

* Complete end-to-end authorization, security and usability testing.
* Add hardened file scanning and parser isolation for production environments.
* Validate backup and restore, retention, monitoring and performance.
* Evaluate cloud deployment and automated integration/delivery pipelines.
* Conduct institutional pilot testing and requirements validation.

## Documentation

|Guide|Description|
|-|-|
|[Research workspace upgrade](docs/AI-4.2-UPGRADE.md)|AI configuration, OCR, attachment workflow and acceptance tests|
|[Enterprise setup](docs/ENTERPRISE-SETUP.md)|Identity, onboarding, SMTP and migration safety|
|[Engineering baseline](docs/ENGINEERING-BASELINE.md)|Requirements, analysis, design and release gates|
|[Acceptance plan](docs/ACCEPTANCE.md)|Earlier operational acceptance scenarios|
|[4.2 verification evidence](docs/TEST-EVIDENCE-4.2.md)|Verified checks and outstanding runtime tests|

Earlier release documents are retained for historical context. Use the latest setup and verification guidance for the current candidate.

## Author

**Minenhle Excellent Ndlovu**

Software development · Computer Science · Chemistry · Scientific research technology

[GitHub profile](https://github.com/ExcellentNdlovu399)

\---

Developed as part of the **EXCELVANTA Technologies** product initiative.

