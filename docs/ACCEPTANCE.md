# Acceptance and release verification plan

Use fictional data and isolated test databases. Record actual result, evidence, tester, date and defect for each case; none marked passed until executed. Owner: founder; independent QA/security reviewer and pilot representative to be appointed. Preserve the original SPMP acceptance IDs.

| ID | Test and expected result | Current evidence |
|---|---|---|
| AT-01 | Researcher cannot approve own experiment; eligible independent supervisor approves; history records actor | SQL test authored; not run |
| AT-02 | Receive/consume stock, reject negative quantity, check balance and event in database | Unit and SQL tests authored; not run |
| AT-03 | Two tenant accounts; try another org's list/detail/search/download/export/AI by direct URL and POST; no data revealed | SQL test subset authored; full system pending |
| AT-04 | Back up both databases, restore into separate environment; reconcile records/keys and measure RPO/RTO | Pending |
| AT-05 | Lab manager completes inventory/report task without help | Pilot UAT pending |
| AT-06 | Anonymous GET and POST Register unavailable; ordinary user cannot onboard or provision; old unmanaged user denied | System pending |
| AT-07 | SuperAdmin provisions administrator, mail activation link sets password; reuse/expired/bad token rejected; admin provisions team | System pending |
| AT-08 | Provisioner creates one organization only; unauthorized role assignment rejected; verify duplicate/concurrent creation | System pending |
| AT-09 | SuperAdmin accesses only organization/admin metadata; try tenant URLs, exports, attachments, AI even with old membership; denied | Unit policy + system pending |
| AT-10 | Each role sees only permitted modules; students see own scoped records; suspended accounts and organization denied; stale session rejected | Unit/SQL subset; system pending |
| AT-11 | Enter letters into numeric fields, negative/overflow, invalid enum/date, whitespace/overlong text, bypass JS via direct POST; errors without changes | Unit subset; system pending |
| AT-12 | Overlapping booking rejected, maintenance status honored, row version protects concurrent edits | Existing and manual tests pending |
| AT-13 | Valid PDF/DOCX/PPTX/text/PNG/JPEG accepted; oversize, extension mismatch, malformed Office files and HTML rejected; no traversal or public file access | Unit subset; parser/runtime pending |
| AT-14 | Real Ollama text and vision request; unsupported vision rejected; external provider disabled unless org approved + consent; evidence scoped; prompt injection does not grant data/write access; chat delete | Provider/system pending |
| AT-15 | Actor and timestamps correct; privacy notice accurate; deletion and retention documented; errors do not expose tokens or data | Manual review pending |
| AT-16 | CSRF, direct URL, session invalidation, rate limits, upload abuse, dependency scan, penetration test | Independent review pending |
| AT-17 | Keyboard-only, screen reader, contrast, zoom and mobile/tablet; WCAG 2.2 AA target | Audit pending |
| AT-18 | p95 <2 s core requests at 20 users; record AI latency separately | Load test pending |

Run `dotnet test --logger "trx"`. Opt-in SQL integration: set `LABSPHERE_TEST_SQL` to a **test** SQL Server connection string with create/drop permission. Test creates a random `LabSphereTest_<guid>` database and removes only that generated database. Never point to production. Existing test suite plus new EnterprisePolicyTests and EnterpriseSqlTests must pass; skipped SQL tests do not count as passes. Collect TRX outputs. Full MVC/end-to-end coverage still needs implementation/execution; this plan is not an executable acceptance suite. Pilot signoff: institution representative __________ date __________; QA reviewer __________; founder __________. All Must and critical gates must pass, support contact and rollback plan approved, before a real-data pilot.
