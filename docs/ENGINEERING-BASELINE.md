# LabSphere 4.1 — requirements and engineering baseline

Status: candidate for verification; not a certified LIMS. Source: EXCELVANTA business proposal, specification and SPMP (draft 0.1, 8 Dec 2026), pp. 4, 7–9, 12–14; updated with founder's closed-provisioning and privacy requirements. EXCELVANTA is a proposed business, not represented as a registered company. Creator: Minenhle Excellent Ndlovu. RADI is interpreted here as Requirements, Analysis, Design, Implementation; verification and acceptance follow. If the institutional RADI definition differs, update the terminology before sign-off.

## Requirements and traceability
| ID | Requirement / implementation | Verification gate |
|---|---|---|
| FR-01 + EA-01 | Closed provisioning; platform entitlement; tenant role checks, no platform research access | AT-06–10; unit/SQL/API/browser |
| FR-02/05 | Chemical and stock invariants; actor/time history | AT-02, AT-11 |
| FR-03 | Equipment, status, maintenance, booking | AT-12 |
| FR-04 | Submit, review, independent supervisor | AT-01 |
| FR-06 | Role/owner-scoped search, reports and download | AT-03 |
| FR-07 | Scope-filtered alert and dashboard data | AT-03, AT-05 |
| FR-08 + EA-02 | Validated bounded uploads, safe text extraction | AT-13 |
| FR-09 + EA-03 | Read-only AI, vision capability setting, evidence, optional private chat history and external consent | AT-14 |
| EA-04 | Field-level errors, input types and invalid binding rejection | AT-11 |
| EA-05 | Privacy notice, provenance, account attribution and branded activation | AT-07, AT-15 |
| NFR-01/02 | Least privilege, TLS, password hashing, secrets outside source | AT-03/06/09/10 and security review |
| NFR-03 | p95 core request latency <2 s at 20 concurrent users | Measured pilot load test; no claim yet |
| NFR-04 | RPO 24h, RTO 8h | Restore timed in representative environment |
| NFR-05 | WCAG 2.2 AA target, responsive, keyboard usability | Manual + automated accessibility audit |
| NFR-06 | No unresolved high/critical security issues | Dependency scan and independent security review |
| NFR-07 | Actor/time and operational events; no ordinary history edits | AT-02/15; tamper-evidence remains open |
| NFR-08 | Retention/deletion rules | Privacy assessment, contractual retention and deletion exercise |

## Analysis and design
Assets: research data, personal data, credentials, documents, AI prompts and outputs. Threats: cross-tenant identifiers, role escalation, stale sessions, unauthenticated registration, arbitrary files, prompt injection, disclosure to external providers, races and backup loss. Controls in candidate: explicit managed identity role, provisioning entitlement, membership and role/owner filters, no SuperAdmin tenant access, private file retrieval, bounded parser, external AI allowlists, CSRF, row versions, error pages, structured logging without tokens. Existing two-database modular monolith retained; shared operational record schema preserved. Cross-database account provisioning is not atomic; failed commit can leave inaccessible orphan membership and requires review. Privileged DB/server operators are outside application authorization and can technically inspect data. Physical tenant isolation, full laboratory/project assignment authorization, mandatory administrator MFA and tamper-resistant audit records are not delivered. Role/ownership filters are fixed policies, not custom enterprise permission sets.

## Implementation and validation stages
1. Requirements baseline and risk register: founder + pilot buyer approve scope and responsibilities.
2. Analysis: threat model, data flows, permission matrix, retention/data ownership and workflow analysis.
3. Design: layered architecture, permission defaults, safe activation, validated forms, accessible interface, controlled AI evidence.
4. Implementation: supplied source and preserved migrations; no new schema or cloud deployment.
5. Unit, integration, system, negative authorization, performance, accessibility, recovery and user acceptance tests: see ACCEPTANCE.md and TEST-EVIDENCE.md. Code authored does not mean tests passed.
6. Pilot gate: independent QA/security review; data protection/legal review (including applicable POPIA responsibilities); license register, vendor/data-processing review, restore and rollback exercise, signed customer acceptance and support process. Scope is teaching/research pilot, not accredited clinical/regulated workflows. Market demand and pricing require interviews and paid pilot validation, not software feature claims.

Release decision: **NO-GO for production until evidence is collected.**
