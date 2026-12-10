# Working on MediCare

Start with [project baseline](docs/PROJECT_BASELINE.md), [decisions](docs/DECISIONS.md) and the next open task in [progress](docs/PROGRESS.md). Read the matching [plan](docs/IMPLEMENTATION_PLAN.md), [requirements trace](docs/TRACEABILITY.md), [business rules](docs/BUSINESS_RULES.md) and [architecture](docs/ARCHITECTURE.md). Use the discovery report for page-level sources and the audit for the historical schema, endpoints and verification evidence.

Inspect the current branch, working tree, callers, configuration and relevant tests before editing. Preserve uncommitted work, including user changes to project files and documents. Avoid displaying configuration values or diffs containing old secrets. Keep scope to one small, verifiable task or an explicitly requested milestone. Retain existing routes, UI, historical migrations and behavior unless the task changes them. Use synthetic data and a dedicated disposable SQL Server database for relational tests. Do not apply migrations to shared databases during development verification.

Record approval status explicitly when implementations conflict with the sources. Do not invent instructor decisions. Run the task's acceptance checks and record commands, results, remaining risks and the next task in docs/PROGRESS.md. Update docs/TRACEABILITY.md with the implemented subset and evidence. Update decisions when an owner resolves an open question. Keep user secrets, provider credentials, access tokens and database contents outside Git.

## Five-hour execution budget

For OPS-01 and subsequent MediCare milestones, read actual five-hour usage before starting and at meaningful checkpoints. If unavailable at startup, request manual authorization. Below 80% continue normally. At 80–84% assess remaining work and check more often. At 85–89% finish a safe, recoverable checkpoint and document outstanding work. At 90% consumed or 10% remaining stop implementation immediately. Avoid expensive new operations near the ceiling. Estimates cannot replace actual readings. Leave no active transaction or partially applied migration. Report consumption, remaining allowance, reset time when available, completed and remaining work, changed files, verification, Git status and continuation steps. Resume only after explicit authorization, including after a reset.

## Multi-agent continuity protocol

Development may alternate between OpenAI Codex, Google Antigravity and other implementation agents. Every implementation agent must:

1. Read `AGENTS.md` and `docs/HANDOVER.md` before starting.
2. Inspect the existing working tree, branch and checkpoint refs before editing.
3. Preserve accepted engineering decisions, historical migrations and team changes.
4. Continue the authorized milestone rather than restarting or redesigning scope.
5. Protect `MediCare_ManualDev`; never migrate, seed, reset or test against it.
6. Use uniquely named disposable SQL Server LocalDB databases for automated and browser verification.
7. Update `docs/PROGRESS.md` and `docs/HANDOVER.md` before ending.
8. Preserve existing recoverable checkpoints (`refs/checkpoints/*`) and create a new local checkpoint after verified milestone completion.
9. Report incomplete, skipped or unverified work honestly without inventing test or quota readings.
10. Never begin another milestone (e.g., OPS-02) without explicit project-owner authorization.

## Academic MVP through 14 December 2026

Follow the five-phase roadmap in docs/IMPLEMENTATION_PLAN.md. Deliver working, authorized browser-to-SQL workflows first. Record cosmetic or non-blocking UI changes in docs/UI_BACKLOG.md. Reserve time for verification and handover before 85% usage.
