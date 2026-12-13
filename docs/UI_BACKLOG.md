# UI Backlog & FINAL-01 Audit Classification

| ID / Priority | Category | Finding & Status | Resolution / Next Action |
|---|---|---|---|
| **UI-FIX-01 (Resolved)** | P1 Workflow | Manager-facing Receptionist creation interface (`ManagerStaffAdmin.jsx` → `POST /api/Manager/create-receptionist`). | **Resolved in Phase 3 (`FIN-01 + ADM-01`)**; confirmed working. |
| **SEC-FINAL-01** | P0 Security | `AssistantService` previously included caller's personal upcoming appointment text in `ClinicFacts` sent to `IAiAssistantProvider`. | **Fixed in FINAL-01:** `LocalClinicData` answers own-appointment queries strictly locally; external providers receive only public directory/policy metadata. |
| **INT-FINAL-01** | P1 Integration | Patient `profile` / `access` displayed bare placeholder text (`Signed in as ...`), and `home` exactly duplicated `directory`; initial fix had role casing mismatch (`'Patient'` vs normalized `'patient'`). | **Fixed in FINAL-01:** Replaced with [AccountProfile.jsx](file:///C:/DEPI%20Project/MediCare-Clinic-Management-Appointment-System/src/features/patient/AccountProfile.jsx) using live `/appointments/mine`, `/finance/mine`, `/clinical/patients/me/records`, and notification counts; consolidated redundant `access` nav link while keeping route fallback. |
| **UI-P2-01** | P2 Usability | Patient sidebar/bottom nav & Doctor workspace (`Consultations`, `Notes & prescriptions`, `Follow-up`) share `ClinicDay` cleanly but lack direct tab-specific initial filters (e.g., `Completed` or `FollowUp` focus). | Deferred to focused UI refinement phase. |
| **UI-P2-02** | P2 Responsive / A11y | Horizontal table scrollbars, mobile spacing across cards/forms (`ManagerOverview`, `CollectionsWorkspace`), keyboard modal focus/trap & contrast audit across Light/Dark themes. | Deferred to focused UI refinement phase. |
| **UI-P2-03** | P2 Clinical Presentation | Clinical amendment diff layout and rich attachment preview (PDF/image inline vs download). | Deferred to focused UI refinement phase. |
| **UI-P3-01** | P3 Cleanup / Cosmetic | Unused Phase-0/UI-01 prototype components (`DemoProvider.jsx`, `src/data/demo.js`, `AboutDialog.jsx`, `WorkspaceContent.jsx`, `PatientHome.jsx`, `ReceptionDesk.jsx`, etc.) remain unimported in repo. | Safe to archive or prune during final cleanup (`REL-01`); zero runtime exposure today. |
| **UI-P3-02** | P3 Bundle Tuning | Vite production chunk warning (`index-*.js` ~703 kB uncompressed; `DoctorCalendar` already code-split). | Optional `rollupOptions.output.manualChunks` tuning during `REL-01`. |

### Confirmed Live Connected Workspaces
All active routes across **Patient**, **Receptionist**, **Doctor**, and **Manager** in [roles.js](file:///C:/DEPI%20Project/MediCare-Clinic-Management-Appointment-System/src/app/roles.js) and [Shell.jsx](file:///C:/DEPI%20Project/MediCare-Clinic-Management-Appointment-System/src/components/layout/Shell.jsx) consume live authorized REST/SignalR APIs backed by SQL Server LocalDB.

## FINAL-02 and REL-01 · 12 December 2026

FINAL-02 completed doctor consultation, record and follow-up filters, tablet directory overflow fixes, focus treatment and light/dark responsive checks. Antigravity removed the unused prototype files in the preserved final-ui tree. A full keyboard/screen-reader and contrast audit, richer clinical previews and the nonblocking Vite chunk-size warning remain open.
