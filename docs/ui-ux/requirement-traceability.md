# MediCare requirement traceability

## Scope and evidence

The only detailed requirement text available in this workspace is the user-provided baseline. There is no Team Handoff v1.0 PDF, database-design PDF/Markdown, Additional Deliverables DOCX, ER image, original assignment PDF, or source list containing acceptance-criteria statements, UC-MC use-case text, POL policy text, or complete SC scenario definitions. The exact crosswalk requested cannot be responsibly reconstructed from numeric ranges alone. This is a source-document gap, not evidence that the underlying project requirement is undecided. The trace below maps only identifiers/topics explicitly supplied in the prompt; it does not fabricate story IDs, AC identifiers or mappings.

**Status key:** `Designed` = interface plan documented; `Prototyped` = local synthetic UI interaction exists; `Partially represented` = some aspects shown, material parts remain absent; `Not yet represented` = no specific screen/interaction; `Blocked by unresolved requirement` = cannot accurately design until stated OPEN decision resolves; `Requires backend implementation or verification` = visible design only, execution requires real backend/integration evidence. A prototype status never implies requirement acceptance or production implementation.

## RQ-001–RQ-027

| Identifier | Supplied topic | Related screens / interactions | Status | Fidelity / backend boundary |
|---|---|---|---|---|
| RQ-001 | Account / identity | AUTH-01, ID-01, ID-02, ADM-03 | Partially represented | Registration/access, verification and account-link review shown; Identity, tokens, role assignment, suspension and audit enforcement require backend. |
| RQ-002 | Account / identity | AUTH-01, ID-02, ADM-03 | Partially represented | Assisted duplicate review and Manager decision step; evidence method remains OPEN D-05. |
| RQ-003 | Account / identity | ID-01, AUTH-01 | Partially represented | Profile/contact preferences and verification states; no contact is actually verified. |
| RQ-004 | Account / identity | AUTH-01, ID-02, ADM-03 | Partially represented | Recovery and privileged account lifecycle are design representations; no authentication/provider behavior. |
| RQ-005 | Directory, schedules, availability | DIR-01, SCH-01, SCH-02, ADM-03 | Partially represented | Directory, specialization, availability, profile placeholder and single clinic; doctor display-name/image/description schema gap remains. |
| RQ-006 | Directory, schedules, availability | DIR-01, SCH-01, SCH-02 | Partially represented | Published-only slots and accessible agenda list illustrated; no real calendar/schedule data. |
| RQ-007 | Directory, schedules, availability | DIR-01, BOOK-01 | Partially represented | Filters and slot selection shown; actual type/fee/time eligibility requires server validation. |
| RQ-008 | Booking | BOOK-01 | Partially represented | Confirmation/conflict/terms and boundary examples shown; no transaction, concurrency, or idempotency proof. |
| RQ-009 | Appointment views | HOME-01, APT-01 | Partially represented | Patient/operational views and saved fee label; synthetic in-memory examples only. |
| RQ-010 | Appointment views | APT-01 | Partially represented | Role-specific screen and status separation; history/version/audit storage not implemented. |
| RQ-011 | Cancellation | APT-02, MSG-01 | Partially represented | Cutoff boundary and assistance reason represented; no persisted transition/reminder cancellation. |
| RQ-012 | Reschedule / schedule changes | APT-03, SCH-01, SCH-02 | Partially represented | Original-preserved failure, schedule proposal and impact review; concurrency and atomic workflow require backend. |
| RQ-013 | Leave / schedule | SCH-01, SCH-02 | Partially represented | Pending vs approved, no self-approval, stale refresh; manager decision and schedule version not persisted. |
| RQ-014 | Clinic cancellation assistance | APT-03, ID-02, MSG-01 | Partially represented | Contact work, attempts/agreement and failed replacement states; no real contact, agreement or replacement is stored. |
| RQ-015 | Check-in | OPS-01, OPS-02, CLN-01 | Partially represented | Same-local-day and visit state rules described; server clock, actor and correction audit absent. |
| RQ-016 | Attendance | OPS-02, CLN-01 | Partially represented | Queue order, no-show boundary and distinct arrived-not-seen state shown; competing transitions/corrections need backend. |
| RQ-017 | Clinical access | CLN-02, CLN-03, CLN-04, CLN-05 | Partially represented | Relationship/authorship boundaries communicated and patient draft absent; authorization must be enforced at every API/query/download. |
| RQ-018 | Notes / amendments | CLN-02 | Partially represented | Draft/final/amend UI and required-not-assessed reason; no clinical persistence or attributed history. |
| RQ-019 | Follow-up | CLN-03 | Partially represented | Recommendation-bound eligibility and consumption/release rules described; no recommendation state is persisted. |
| RQ-020 | Prescriptions | CLN-04 | Partially represented | Draft/final/history/print design described; no prescription creation or release. |
| RQ-021 | Clinical documents | CLN-05 | Partially represented | Type/size UI limit; actual type inspection, malware, private storage, retention, recovery and authorized download are not implemented (D-04). |
| RQ-022 | Inbox | MSG-01 | Partially represented | Inbox/read states illustrated locally; persistence and live refresh are absent. |
| RQ-023 | External messages / reminders | MSG-01, APT-02 | Partially represented | Channel states/retry/reminder semantics disclosed; no Twilio, SendGrid, SignalR or delivery. |
| RQ-024 | Collections | FIN-01 | Partially represented | Manual collection/refund arithmetic interaction; no ledger transaction, audit or completed-visit validation service. |
| RQ-025 | Reports / exports | ADM-01 | Partially represented | Ratios, N/A, filters and simulated exports shown; aggregate correctness, formula protection and real PDF/Excel files unverified. |
| RQ-026 | Settings / historical terms | ADM-02 | Partially represented | Initial values, validation examples and old-term preservation explained; no config/history or booking-impact workflow execution. |
| RQ-027 | Responsive / accessible UI | SYS-01 and all screens | Designed | Responsive breakpoints, semantic controls, focus, live feedback and list alternative included; no formal accessibility audit/certification. |

## Use cases, policies and acceptance criteria

| Identifier range | Source data provided | Crosswalk status | Reason |
|---|---|---|---|
| AC identifiers (all) | No AC identifiers or verbatim acceptance criteria supplied | Not yet represented | Cannot map a screen to an unnamed acceptance criterion. |
| UC-MC-01–UC-MC-23 | Range supplied only; no titles, actor steps or expected outcomes | Not yet represented | User flows above are derived from baseline facts, not guessed use-case numbers. Map after the handoff is available. |
| POL-01–POL-14 | Range supplied only; policy text / titles unavailable | Not yet represented | Rules are represented by topic above, but policy numbering must not be invented. |

## SC-01–SC-40

| Identifier(s) | Supplied scenario information | Related screen / behavior | Status |
|---|---|---|---|
| SC-01–SC-02, SC-05–SC-10 | No individual scenario text supplied | No exact mapping assigned | Not yet represented |
| SC-03 / SC-04 | Cancellation at cutoff vs +1 minute | APT-02; inclusive boundary / denial | Prototyped |
| SC-11 | Late reschedule measured from original start | APT-03; cutoff explanation | Partially represented |
| SC-12 / SC-13 | 2-hour minimum: +30 min rejected, +2h allowed | BOOK-01 boundary selector | Prototyped |
| SC-14 | Exactly 30 × 24h allowed | BOOK-01 boundary selector | Prototyped |
| SC-15 | No scenario detail in supplied baseline | No exact mapping assigned | Not yet represented |
| SC-16 | 15-minute gap fits follow-up, not consultation | CLN-03 | Partially represented |
| SC-17 | Existing booking retains old duration after change | ADM-02 | Partially represented |
| SC-18–SC-20 | No individual scenario text supplied | No exact mapping assigned | Not yet represented |
| SC-21 | Stale leave impact set requires refresh | SCH-02 | Prototyped |
| SC-22 | Unreachable patient contact remains open | APT-03 / contact work | Prototyped |
| SC-23 | Lost replacement slot keeps original clinic cancellation/contact unresolved | APT-03 | Prototyped |
| SC-24–SC-25 | No individual scenario text supplied | No exact mapping assigned | Not yet represented |
| SC-26 / SC-27 | Early/late arrival; queue follows scheduled time | OPS-02 | Partially represented |
| SC-28 / SC-29 | No automatic no-show; left before consultation distinct | OPS-02 | Partially represented |
| SC-30–SC-37 | No individual scenario text supplied | No exact mapping assigned | Not yet represented |
| SC-38 | 500 EGP charge / 300 collection / 100 refund → 200 net / 300 balance | FIN-01 | Prototyped |
| SC-39 | Patient overlap vs touching appointment boundary at 10:30 | BOOK-01 boundary rule disclosure | Partially represented |
| SC-40 | No scenario detail in supplied baseline | No exact mapping assigned | Not yet represented |

## Source-code discrepancy notes

The repository initially contained a static HTML/CSS/JavaScript demo and no backend, package manifest, ASP.NET project, tests, routes or integrations. Its previous visible mock included hard-coded apparent successful booking/payment states, external delivery claims, role navigation gaps and data/values without consistent synthetic/INITIAL SETTING labels. The active UI has been replaced by a single static prototype root, with local-only synthetic operations and explicit status disclosures. No backend/business/data files, credentials, deployment configuration or external services were present or changed.

The full legacy HTML remains in the existing static entry point but is hidden from the active presentation; the previous asset stylesheet remains linked before the isolated prototype stylesheet. The codebase was not a production app with routes or verified data access, so there is no evidence about backend parity.
