# LabSphere 4.2 — Intelligent Research Workspace
**EXCELVANTA Technologies • Minenhle Excellent Ndlovu • Engineering release candidate**

This focused upgrade retains all existing LabSphere 4.1 operational modules, closed provisioning, identity/application databases and tenant boundaries. It changes the AI workbench rather than replacing the institution's data. No cloud computing or DevOps changes are included.

## 1. Upgrade safely in Visual Studio

1. Back up both databases and the source folder, including any locally generated migrations. Extract 4.2 into a separate folder. Do not delete the current databases or overwrite a locally modified migration history.
2. Open `LabSphere.slnx` in Visual Studio with .NET 10 SDK and set **LabSphere.Web** as the startup project. Keep the existing connection strings and User Secrets. The UserSecretsId and original migration files are unchanged. During upgrade set `SeedSettings:Enabled=false`.
3. In a terminal at the solution root run:
   ```powershell
   dotnet restore
   dotnet build
   dotnet test
   ```
   Restore needs access to NuGet. Resolve any compiler/test errors before using institutional records. Do not disable vulnerability auditing for release.
4. **No new migration is expected.** This version stores opt-in protected evidence in the existing conversation JSON column. If databases are already at the correct schema, no Update-Database command is necessary. Keep your locally applied migration IDs and their Designer/snapshot files. If migration history differs from this archive, follow the enterprise guide and reconcile before any change.
5. Start using Ctrl+F5. Sign in as a managed organization member, not a platform superadmin. Open **Research assistant**. Existing conversations remain readable; old turns simply have no retained attachments.

## 2. Local models: text plus vision
Your existing qwen2.5vl:3b configuration may be kept as the default. Alternatively install both approved models on your Windows computer:
```powershell
ollama pull llama3.2:3b
ollama pull qwen2.5vl:3b
ollama list
Invoke-RestMethod http://127.0.0.1:11434/api/tags
```
Keep Ollama running locally. On a CPU-only laptop, long uploads and vision generation can be slow; choose a short test first. Install only models compatible with your installed Ollama version and available memory. In Visual Studio right-click **LabSphere.Web → Manage User Secrets**. Merge these AI settings with your existing secrets; do not replace your other sections:
```json
{
  "AI": {
    "AllowExternal": false,
    "AllowPubChem": false,
    "Ollama": {
      "Enabled": true,
      "Model": "llama3.2:3b",
      "Vision": false
    },
    "AdditionalModels": {
      "local-vision": {
        "Provider": "ollama",
        "Model": "qwen2.5vl:3b",
        "Enabled": true,
        "Vision": true
      }
    }
  }
}
```
Restart. The Approved model dropdown now displays actual model IDs and text/vision capability; choose local-vision for photographs and embedded images. Set Vision true only for a model independently verified to accept image inputs. A model alias is allowlisted by the server; users cannot supply endpoints or arbitrary model IDs. Enabled indicates configuration, not a connectivity check. The local endpoint is fixed to loopback and common cloud tags are disabled; only install genuinely local, trusted models. Network isolation of the Ollama process is an institution's additional responsibility.

Additional Gemini/OpenAI models may be configured with Provider equal to gemini/openai and the API key in the corresponding provider section. External access still requires AI:AllowExternal=true, AI:ExternalOrganizations containing the organization GUID, and explicit per-request user consent covering all transmitted portions. Do not enable remote AI for private data without an approved agreement. Gemini uses the existing generateContent family; OpenAI uses Responses with store:false. No provider data-retention guarantee is made.

## 3. Optional offline OCR (scanned PDFs/images)
Text-searchable PDFs and Office text extraction work without OCR tools. For scans, install trusted maintained builds of Tesseract OCR (with English trained data) and Poppler's pdftoppm on the **same computer as LabSphere.Web**, and verify their executables at the terminal:
```powershell
& "C:\Program Files\Tesseract-OCR\tesseract.exe" --version
& "C:\Tools\poppler\Library\bin\pdftoppm.exe" -v
```
Paths are examples; adapt them to your installation. Do not download unverified executables. Merge into AI User Secrets:
```json
{
  "AI": {
    "Ocr": {
      "Enabled": true,
      "TesseractPath": "C:\\Program Files\\Tesseract-OCR\\tesseract.exe",
      "PdfToPpmPath": "C:\\Tools\\poppler\\Library\\bin\\pdftoppm.exe"
    }
  }
}
```
Restart. Image OCR requires Tesseract; scanned PDF OCR requires both tools. A text-only model can use OCR-extracted image text. A vision model interprets supported raster images directly. PDF pages with little/no extractable text are rendered at bounded size and passed to OCR; OCR is not a reliable way to read all scientific charts, equations, handwriting or mixed scan/text pages. Office embedded images use vision or text OCR. Unknown vector formats and external media are not fetched. OCR runs locally, with fixed arguments, no shell, 60-second per-process timeout, and temporary directories cleaned on ordinary completion/failure; host crash cleanup, native process isolation and malware scanning remain deployment requirements.

## 4. Workbench behavior
- Choose up to **4** supported files, 4 MB each, 12 MB combined. Files are PDF, DOCX, PPTX, TXT, CSV, PNG and JPEG. The send form supports a file picker, drag/drop, removable file queue, client feedback and independent server validation.
- Ask a question such as “Check this proposal; identify strengths and weaknesses.” General knowledge now supports uploaded evidence; it indicates no workspace records only if there is no evidence at all.
- PDF: all pages within a 60-page limit; text extraction or local OCR for low-text pages. PPTX: all slides in manifest order within 60 slides, table cells, supported referenced image media. DOCX: main body paragraphs, tables and supported referenced raster media. No full Office/HTML rendering, headers/footers, speaker notes, charts as data, macro execution or legacy Office support.
- Limits: 120,000 extracted characters per request, 8 supported images, 12 MB combined raw visual data, 36 analysis batches. Unsupported Office images are explicitly identified when encountered. Oversize requests are rejected, not silently truncated. Text is partitioned into sections; each section's evidence is reviewed, notes are consolidated and the final answer is synthesized. Summaries can omit details; this is bounded map/reduce, not lossless long-context retrieval or vector indexing.
- Select **Retain extracted text and supported images** before sending if follow-up questions need access to the evidence. Original raw Office/PDF files are not retained by this feature. The current retained set is protected using ASP.NET Core Data Protection, scoped by organization, conversation and user. In a later turn select **Include retained files in this question**. Fresh attachments or reused files become the new retained set only if retention is checked. Only the latest retained set exists per conversation. Selected saved laboratory-record attachments are reauthorized each request and are not copied into retained uploads.
- **Forget retained attachments** immediately removes that protected payload from the active conversation. Question, generated answer, file names and previous backups remain. Delete conversation removes the active conversation. Keep the application Data Protection keys backed up and protected; key loss makes retained evidence unreadable. This is not encryption of all SQL data; DB administrators and operators with both data and keys are trusted.
- Live progress during extraction, OCR/section analysis and final real token streaming from Ollama NDJSON, Gemini SSE or OpenAI SSE. Stop requests cancellation. Partial streamed output is provisional, never recorded as a completed turn until provider completion, access recheck and successful database save. Refresh history after cancellation if save may already have begun.
- Responses support safe Markdown headings, emphasis, lists, tables, inline code and fenced code with basic lexical syntax highlighting. Raw HTML is treated as text. Copy answer preserves original Markdown, and code blocks have copy buttons.
- Two simultaneous analysis jobs per host, existing per-account rate limit, 5-minute provider-call and 25-minute request-analysis limits. Very long documents may need splitting on slower machines.
- Read-only AI: no unrestricted SQL, shell, lab-record changes or autonomous tool execution. SuperAdmin cannot open a tenant assistant. The existing role and membership checks continue to control selected records. External providers are opt-in. Generated claims still require independent verification.

## 5. Acceptance matrix (run on your local machine)
All rows below must be executed before an institutional pilot; source-level unit/integration tests are included, not a claim of a passing runtime build.

| ID | Test | Expected |
|---|---|---|
| A01 | Ask a plain chemistry question with text model | Visible streamed answer; saved history |
| A02 | Upload proposal DOCX, ask “check this” | Review based on supplied content, not “No workspace data was selected” |
| A03 | Upload 4 small TXT/CSV/PDF/DOCX files, remove one | Removed file not transmitted; remaining sources listed |
| A04 | Attempt 5 files, wrong extension, >4 MB file or >12 MB total | Clear rejection on client and server |
| A05 | DOCX containing paragraph and data table | Paragraph and cells represented; confirm against original |
| A06 | Reordered PPTX slides with a chart screenshot | Correct slide order, supported raster image analysed by vision |
| A07 | Analyze searchable PDF 13+ pages (under limits); seed unique fact on final page | All extracted pages processed; ask specifically for final-page fact and verify |
| A08 | Scan a text-only PDF with OCR turned off, then on | Clear setup error, then recognized text with OCR warning |
| A09 | Upload PNG with text model (OCR off), then vision model | Capability error, then image answer |
| A10 | Enable retention, ask follow-up with reuse, forget it | Evidence available only when selected, then removed |
| A11 | Two users in same org and two different organizations | Cannot open/forget/delete other user's conversation via crafted URLs |
| A12 | Try tenant route as SuperAdmin; revoke membership during generation | Access denied; no completed turn saved after revocation |
| A13 | Stop Ollama or interrupt network mid-answer | Controlled error, partial text marked unconfirmed and not saved |
| A14 | Send with remote provider disabled or without consent | Server denial; no external transfer |
| A15 | Generate table, code, and strings like <script>alert(1)</script> | Structured safe rendering; no executed markup |
| A16 | Cancel generation; send again; test concurrency and expired cookies | Controls recover; limits work; no silent failures |
| A17 | Check SQL migration history before and after upgrade | No new migration created; existing operational data remains |
| A18 | Test mobile, keyboard, dark theme and high contrast | File picker, progress, scrollable tables/code and controls usable |
| A19 | Invalid PDF, ZIP expansion, corrupt Office XML, macro-enabled document | Controlled rejection; no macros or external relationships executed |
| A20 | Use retention with key loss on disposable test DB | Controlled decryption failure; forget and re-upload recovery |

## 6. Engineering files and provider references
- Application/AI/AiContracts.cs: contracts, form controls and compatible conversation JSON.
- Infrastructure/AI/AiAssistant.cs: access and consent, job limits, orchestration, protected context, save.
- EvidenceExtractor.cs / OfficeText.cs / LocalOcr.cs: bounded extraction and OCR.
- EvidenceAnalysis.cs: whitespace-aware chunks and hierarchical synthesis.
- EvidenceProtection.cs: protection purposes and job slots.
- AiProvider.cs: approved model selection and native provider streaming.
- Web/Controllers/AiController.cs, Views/Ai/Index.cshtml, wwwroot/js/ai.js, wwwroot/css/ai.css: progressive workbench.
- IntegrationTests/AiResearch42Tests.cs: stream completion/interruption, model allowlist, chunk coverage, combined bounds, Office structure, legacy history and protection scope.

Official API references: https://docs.ollama.com/api/chat ; https://ai.google.dev/api/generate-content ; https://developers.openai.com/api/docs/guides/streaming-responses ; https://developers.openai.com/api/reference/resources/responses/streaming-events .

## 7. Release limitations and gates
This is source code, not a validated executable. This build environment lacks the .NET 10 SDK, SQL Server and running Ollama; all .NET compilation, database integration, OCR-through-MVC, actual AI quality, live provider interoperability, authentication/authorization integration and stakeholder acceptance remain to be independently run. Existing historical tests and reports are not evidence of current test pass. Review privacy and retention policy, malware scanning, sandboxed file parsing, audit, key management, performance quotas, backup recovery and accessibility before real confidential or regulated use. No assertion of POPIA, GxP, ISO or other compliance, production certification or full security audit.
