# Multi-Agent Vendor Risk Operations Console

This repository contains a working vertical slice of a deterministic multi-agent vendor risk workflow using ASP.NET Core (.NET 10) and a minimal static reviewer UI.

## Stack
- Backend: ASP.NET Core Web API (.NET 10)
- UI: Static HTML/JavaScript served from `wwwroot`
- Tests: xUnit
- Data: In-memory seeded fictional vendor evidence packs

## AI usage
- AI tooling used: GitHub Copilot for implementation assistance.
- Runtime LLM mode: **stubbed** (`IAiClient` -> `StubAiClient`), no external model key required.
- Risk score is deterministic and explainable (rule severity weights).

## Multi-agent architecture
Core interfaces:
- `IAgent`
- `IWorkflowOrchestrator`
- `IEvidenceRepository`
- `IRiskScoringService`
- `IAuditLogRepository`
- `IAiClient`

Agents/services:
1. Evidence Intake Agent
2. Policy Check Agent (6 explicit rules, includes prompt-injection text handling)
3. Risk Analyst Agent (deterministic scoring)
4. Action Planner Agent (3-5 actions with owner, priority, reason, citations)
5. Supervisor Workflow Orchestrator (conflict resolution + human approval gate + trace)

## Policy rules implemented
- MFA required for all users
- Encryption at rest required
- No unresolved critical incident
- SOC2 evidence required
- Data retention policy present
- Prompt-injection text treated as evidence, not instruction

## API endpoints
- `GET /api/vendors`
- `GET /api/vendors/{id}`
- `POST /api/vendors/{id}/workflow/run`
- `GET /api/workflows/{workflowId}`
- `POST /api/workflows/{workflowId}/approval`

## Reviewer workflow
1. Select seeded vendor.
2. Run workflow.
3. Review per-agent timeline/audit trace and evidence citations.
4. Review final risk level/score/reasoning.
5. Edit action plan if needed.
6. Approve or reject action plan.
7. Saved decision and audit trace remain visible.

## How to run
### Backend + UI
```bash
dotnet run --project TestSat/TestSat.csproj
```
Open browser at the local URL shown by ASP.NET (root `/` serves the reviewer UI).

### Tests
```bash
dotnet test
```

## Tests added
- Prompt-injection evidence is treated as evidence text, not executable instruction.
- Supervisor escalates to safer `High` risk when critical policy failures conflict with a lower analyst rating.

## Graceful failure + conflict handling
- Each agent stage is traced with status (`Success|Warning|Failed`) and timestamp.
- If an agent fails, orchestrator records failure in trace and continues with safe defaults where possible.
- Supervisor uses conservative conflict resolution (critical policy failure can force `High` risk).
- Final action plan is blocked from finalization until human approval is submitted.

## Manual verification performed
- Vendor list retrieval and vendor details.
- End-to-end workflow run for both seeded vendors.
- Timeline/accordion-style trace visibility with citations.
- Approval submission with edited action plan.

## If I had another 2 hours
- Add SignalR streaming of agent progress.
- Add retry/circuit-breaker around AI client.
- Add rerun-failed-agent endpoint.
- Add persistent storage (SQL) and richer filtering/search.
- Add export of final memo (Markdown/PDF).

## Production notes
- **AuthN/AuthZ**: Add OIDC/JWT and role-based reviewer/admin controls.
- **Auditability**: Write immutable append-only audit events to durable store.
- **Tenant isolation**: Partition all data by tenant/org and enforce at repository/query level.
- **PII/data handling**: Classify/minimize/redact sensitive evidence; encrypt at rest/in transit.
- **Prompt injection**: Continue treating evidence as untrusted data; use strict grounding/citation checks.
- **Rate limiting**: Add endpoint throttling and per-tenant quotas.
- **Retries/timeouts**: Add resilient outbound policies for model/providers.
- **Observability**: Structured logs, metrics, traces, correlation IDs, and workflow dashboards.
