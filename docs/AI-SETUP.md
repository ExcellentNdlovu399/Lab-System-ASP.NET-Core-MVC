# LabSphere 4.0 — Intelligent Research Edition

This release extends the uploaded Operations Edition. It does not add cloud deployment or DevOps. All operational records remain in the application database. AI is a separate read-only assistance layer, not a laboratory safety or certification system.

## 1. Upgrade safely

1. Keep the old solution and back up both SQL Server databases. Extract this archive into a new folder. Open `LabSphere.slnx`; set `LabSphere.Web` as startup project. Use .NET 10 SDK and the matching Visual Studio version.
2. Verify the server and connection strings. Disable development seeding while running migrations (`SeedSettings:Enabled=false` in Web User Secrets). Do not change the password in User Secrets to try to reset an existing administrator password.
3. IMPORTANT: the uploaded Operations archive contained only `InitialApplication` (no generated `OperationsSuite` migration). If your running database already has an OperationsSuite migration, copy your entire previous `LabSphere.Infrastructure/Migrations/Application` folder into the new solution, overwriting the old initial snapshot. Do not copy entity/configuration files from the previous edition. If you generated another migration name, preserve that as well. If you have no copy of an already applied migration, stop and recover it from the original source; do not blindly apply a duplicate table migration.
4. Check the current database via SSMS: `SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;` after choosing LabSphereDB. Compare all entries against files in the new solution. `dotnet restore` and `dotnet build` from the solution root.
5. In Visual Studio Package Manager Console, generate the migration (one line):

```powershell
Add-Migration IntelligentResearch -Context AppDbContext -Project LabSphere.Infrastructure -StartupProject LabSphere.Web -OutputDir Migrations/Application -Args '--environment Development'
```

If your OperationsSuite migration was already applied and you restored its snapshot, the new migration should create only `AiConversations` and its index/foreign key. On a fresh initial schema, it will also contain the operational tables and constraints. Review the generated Up/Down methods before applying. Do not apply if it tries to recreate existing tables or unexpectedly drops data.

```powershell
Update-Database -Context AppDbContext -Project LabSphere.Infrastructure -StartupProject LabSphere.Web -Args '--environment Development'
Update-Database -Context AppIdentityDbContext -Project LabSphere.Infrastructure -StartupProject LabSphere.Web -Args '--environment Development'
```

Alternatively run `Setup-Database.ps1` from the solution root after reviewing connection strings and restoring migration history. Run `dotnet test`. No new Identity columns are required. Do not use `EnsureCreated` against migrated databases. Keep generated migrations in source control (never secrets).

## 2. Local AI — Ollama (default)

Install from https://ollama.com/download/windows. In PowerShell:

```powershell
ollama pull llama3.2:3b
ollama list
Invoke-RestMethod http://127.0.0.1:11434/api/tags
```

Keep Ollama running. If it is not running, start the Ollama app or `ollama serve` (only one instance). The ASP.NET host must be on the same computer as Ollama. Do not expose port 11434 to the internet. Use a downloaded local model; do not configure a cloud model/tag if you need offline data handling. A larger model can be configured by an administrator in User Secrets if hardware allows.

```json
{"AI":{"AllowExternal":false,"AllowPubChem":false,"Ollama":{"Enabled":true,"Model":"llama3.2:3b"}}}
```

Merge with existing Web User Secrets, preserving connection strings and seed settings. Start the MVC app over HTTPS. Sign in, select a workspace, click **Research assistant**. Choose General knowledge and ask a short test question. Generation may be slow on CPU. The interface reports provider errors, not fake answers.

## 3. Optional Gemini / OpenAI / PubChem

Disabled by default. API billing and retention policies vary. Only enable after institutional approval and appropriate data-processing review. For public demo data, add a key and a model ID available in your provider account. Do not paste actual credentials into Git or chat.

```json
{
  "AI": {
    "AllowExternal": true,
    "AllowPubChem": true,
    "Ollama": {"Enabled": true, "Model": "llama3.2:3b"},
    "Gemini": {"Model": "YOUR_AVAILABLE_GEMINI_MODEL_ID", "ApiKey": "YOUR_GEMINI_KEY"},
    "OpenAI": {"Model": "YOUR_AVAILABLE_OPENAI_MODEL_ID", "ApiKey": "YOUR_OPENAI_KEY"}
  }
}
```

Configure only the provider(s) you intend to use. Replace placeholders locally. Restart the application. Use the dropdown and confirm external transmission for each request. Chat history can be excluded using its checkbox. External consent includes the question, chosen record excerpts and prior included exchanges; it is not a legal or institutional authorization substitute. PubChem sends only the separately entered public compound name to NCBI, not the question or lab records. The result is limited to molecular formula, mass and compound IDs; it is not an SDS.

Provider references: https://docs.ollama.com/api/chat ; https://ai.google.dev/api/generate-content ; https://platform.openai.com/docs/api-reference/responses/create ; https://pubchem.ncbi.nlm.nih.gov/docs/pug-rest . PDF text extraction uses PdfPig 0.1.16 (https://www.nuget.org/packages/PdfPig/0.1.16).

## 4. Workflow

- General: no new workspace records; uncheck history for a fresh general question.
- Overview: register counts and up to 12 attention records.
- Inventory: exact current counts for non-disposed containers, low stock and expiry; up to 15 representative attention records. No mixing of units.
- Search: explicit keyword search across record title/code/reference/notes/results. Returns up to 8 bounded excerpts, not exhaustive or semantic search.
- Record: load a record in Evidence & settings (or use Ask AI on a record page), then select Record context. Draft report / Analyse results modes use the same evidence. Answers are drafts only; copy or print after checking them.
- Document: attach a PDF/TXT/CSV to a regular operation record using the existing file form. Open that record in the assistant, select Selected attachment and choose the file. Max 4 MB, first 12 PDF pages, 6,500 characters. No OCR, table reconstruction, vision, full-document indexing or background processing. Treat PDFs as untrusted; do not process unfamiliar files in production until malware scanning and isolated parsing are in place.
- Forecast: choose a chemical container, select Container forecast. Uses the last 30 calendar days of recorded consumption events and current balance; ignores receipts in the projection. Not ML, no purchasing or disposal actions.
- PubChem: enable explicitly, select PubChem properties, enter public compound name, approve external transmission. Links point to returned compound IDs.
- Conversations are private to the account and organization; up to 100 conversations and 24 exchanges each. Only the last three bounded exchanges are supplied when history is enabled. Delete conversation uses POST and removes it from the active SQL database, not backups or external provider systems. No raw context blob is persisted, but generated answers may contain confidential excerpts. A database administrator can access stored content.

## 5. Architecture and limitations

`Application/AI/AiContracts.cs` defines provider and assistant contracts. `Infrastructure/AI/AiProvider.cs` implements fixed REST endpoints; `AiAssistant.cs` checks current user and tenant, retrieves evidence, limits payload, calls model, checks membership again, stores result. `AiConversation` is tenant/user scoped with optimistic rowversion; the AI never executes generated SQL or performs stock, approval or record changes. Existing organization-level read permission model is retained; no per-laboratory ACLs are added. The model instruction is guidance, not a security barrier. No autonomous agents or arbitrary tool calling. No vector embeddings, OCR, trained ML, streaming or live token billing. Provider status means configured, not a health check. Five send attempts per minute per account; global external enablement is controlled by server config. No organization-specific external provider policy or budget controls. A production release needs authorization integration tests, provider policy reviews, file scanning, parser resource isolation, quotas, backups, threat modelling, scientific validation and accessibility audit.

## 6. Verification checklist

- Compile, run tests, generate/review/apply migration. Verify the `AiConversations` table exists. Confirm existing operational records remain.
- With Ollama stopped, send a question and verify a clear error; start Ollama, repeat. Test an enabled external provider only with demo data. Test missing/incorrect API credentials and rate limit.
- Create two organizations and two accounts. Verify non-members cannot read/send/delete any AI thread using another organization's ID. Within the same org, user B cannot read or delete user A's conversation. Confirm external providers remain unavailable when disabled, and server rejects missing consent even with a forged POST.
- Verify exact inventory counts against SQL. Ensure expired/quarantined stock stays unchanged after AI request. Test record and attachment selection using a mismatched tenant/file ID; confirm denied or not found. Try a scanned PDF and a malformed PDF; expect a controlled error. Verify document instruction text cannot trigger any database write.
- Verify saved history, switching workspaces, delete, concurrent send conflict, source links, report copying, mobile layout, keyboard navigation, and dark mode.
- Verify calculation / forecasting with known sample values: 30 units consumed in 30 calendar days, 15 units on hand => estimated 15 days remaining (assuming unchanged usage). Treat no history or zero consumption as unknown.

The release was statically inspected and browser-preview tested, but the .NET SDK, SQL Server, Ollama and live API credentials were unavailable in the build environment. No claim of runtime compilation, provider success or regulatory certification is made.
