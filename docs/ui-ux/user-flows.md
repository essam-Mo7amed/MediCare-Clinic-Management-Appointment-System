# MediCare prototype user flows

> Every outcome below is a **local interaction demonstration with synthetic data**. The front-end prototype does not authenticate users, persist records, reserve slots, deliver notifications, process uploads/collections, or enforce server authorization. Detailed source use-case names and acceptance criteria were not available in the workspace; see [requirement-traceability.md](requirement-traceability.md).

## 1. Patient registration and access

Patient selects **Access & identity** → **Create account** → enters email and password only → required-field validation → the simulated account step opens first profile completion, where the full name is collected. Sign-in also asks only for email and password. **Recover access** asks for email only and returns the same generic response whether an account exists or not; no token or message is issued. No username or full-name field appears in the sign-in/create/recovery forms, no account is created, and no role can be self-assigned. Contact changes remain unverified until a verification workflow exists.

## 2. Discovery and booking

Patient browses directory → filters specialization / illustrative availability → reads supported type, fee, default image, one-clinic placeholder address → selects an offered slot → booking sheet shows doctor/type, current example fee/duration, calculated start/end and window rules → terms checkbox required → Confirm simulates operation → success appears with synthetic reference and Confirmed status. Selection is explicitly not a reservation. Staff flow additionally requires a patient identity selection. Follow-up is offered only for the illustrated author-bound recommendation/doctor/type.

## 3. Booking conflict

At booking, select **Simulate conflict** → submit → conflict and refreshed alternatives are shown; no success or appointment is created. Fee/duration changed scenario requests renewed review. Double-submit button locks after simulated success. These interactions do not verify server concurrency, idempotency, or persisted notifications (D-03).

## 4. Cancellation

Patient opens a confirmed, not-yet-arrived appointment → cutoff is explained before action → exact 24-hour boundary example is allowed → +1 minute example is denied with reception assistance guidance. Staff-assisted late flow requires reason and only before consultation start. Closed/in-progress states are not cancellable via ordinary action. No fees are shown. Demo does not mutate stored history or reminders.

## 5. Reschedule with original preserved on failure

Patient opens booking → original time and terms remain visible → choose replacement, same doctor/type → use original-start cutoff → confirmation rechecks availability/type/window. **Slot lost / stale original** scenario displays failure and explicitly says original appointment remains unchanged and active. Success describes a new version, history and reminder replacement. No backend state changes.

## 6. Doctor schedule and leave

Doctor reads agenda/list alternative → submits leave or working-time proposal → proposal remains Pending and does not alter public availability → Manager opens impact review → affected unstarted appointment list is refreshed if it changed → approve/reject only against current list. Stale-set demo requires refresh before approval. In-progress visits require coordination and are never auto-ended. Private leave reasons are not exposed in patient/reception views. Approved leave withdrawal does not revive cancelled bookings.

## 7. Reception-assisted registration and booking

Reception searches identity/contact first → potential duplicates shown for human review; no automatic merge → contact verification step represented → create patient without portal account or assist with booking → patient, doctor, type, time, fee/terms and consent reviewed → same window rules as patient (no staff override) → simulated confirmation only. Existing identity linking requires verified contact plus Manager identity decision; evidence method remains OPEN D-05.

## 8. Check-in and waiting list

Reception desk shows clinic-wide operational identity and appointment state only → check-in is restricted in explanatory text to Confirmed on clinic-local appointment date → actual arrival and scheduled appointment time are separate → waiting list orders check-ins by scheduled time; early arrivals do not jump ahead → late arrival is a coordination flag. No-show becomes available only after scheduled end and verification, with no automatic timer. Arrived-but-not-seen is distinct. Competing transition requires revalidation in real implementation.

## 9. Consultation and attendance

Assigned Doctor starts a consultation only from Checked in → state changes to In consultation → actual consultation timestamps remain separate from scheduled times and Manager cannot edit them → Doctor finishes visit explicitly, no timer. Visit Finished does not finalize note. Manager-only administrative corrections and Doctor actual-time corrections are disclosed as separate authorities; correction history and reason are backend requirements.

## 10. Note creation and finalization

Assigned author creates draft after consultation start → symptoms required; optional sections may be marked not assessed only with a reason → save draft keeps it author-only → explicit Finalize is separate from visit finish → finalized version is frozen/released → subsequent correction appends attributed amendment with reason, preserving original. Patient view renders only released/finalized examples and never drafts. No real clinical content is stored.

## 11. Prescription creation and printing

Doctor opens prescription editor → create author-only draft → explicit finalization releases patient-visible version → superseding/voiding preserves original with reason and version link → print view layout is designed to exclude navigation controls and include patient, doctor, issue date, instructions, version and status. Current demo only states the print structure; no prescription is generated or printed.

## 12. Clinical documents

Doctor chooses a local file → UI validates filename extension and size against PDF/JPEG/PNG and 10 MB demo limit → states that actual type inspection, malware scanning, private storage, version retention, release and every-download authorization require backend. No file is uploaded or saved. Reception/Manager cannot inspect content; no DICOM viewer.

## 13. Follow-up recommendation and booking

Author creates recommendation only after their completed consultation → recommendation bound to same patient/doctor → eligible follow-up option uses the configured duration and booking window → one active booking per recommendation → completion consumes; cancellation, no-show, or arrived-but-not-seen releases unused recommendation for one same-doctor booking. Cancelled recommendation does not transfer to another doctor. Prototype shows 15-minute fit vs 30-minute non-fit example; no recommendation is persisted.

## 14. Notifications and delivery failure

Operation creates an inbox-first status example → channel state may be queued / accepted / failed / suppressed-stale / unverified / opted out → open/read is a separate state → failed external delivery leaves booking/cancellation intact and visible to reception. Contact messages do not prove patient agreement. Reminders use current version and are suppressed when stale/expired. No Twilio, SendGrid, SignalR or message is called.

## 15. Manual collections and adjustments

Completed-visit charge is distinct from saved scheduled fee → Receptionist or Manager enters positive manual collection amount/method label → excess and non-positive values rejected → Manager refund/reversal requires reason and cannot exceed net collected; originals retained → calculate net collections and outstanding balance. Illustrative arithmetic: 500 EGP charge − 300 collection + 100 refund = 200 net collection; balance 300. No payment form/gateway and no real transaction.

## 16. Reporting and export

Manager selects period and dimension → synthetic preview presents current-state counts and ratios with numerator/denominator → zero denominator displays N/A → patient vs clinic cancellation separate; no-show denominator disclosed → finance distinguishes transaction dates and charges/collections → simulated PDF/Excel click shows no file was generated. Any real export must match filters/totals and protect spreadsheet formula text; non-Managers require backend denial.

## Additional boundary scenarios represented or disclosed

- SC-03/04: inclusive cancellation cutoff / +1 minute denial.
- SC-11: original-start cutoff governs late reschedule even if new slot is far away (rule disclosed; exact datetime scenario not persisted).
- SC-12/13: 10:30 now → 11:00 rejected; → 12:30 meets two-hour minimum.
- SC-14: 30 × 24 hours inclusive; +5 minutes denied.
- SC-16: 15-minute interval vs 30-minute type illustrated in follow-up screen.
- SC-17: existing booking keeps historical duration/fee terms after settings change.
- SC-21: stale affected set requires refresh before manager approval.
- SC-22/23: unreachable contact remains open; replacement slot loss keeps clinic cancellation and contact unresolved.
- SC-26/27: early arrival does not reorder scheduled-time queue; late arrival remains coordination flag.
- SC-28/29: no automatic no-show; arrived-but-not-seen distinct.
- SC-38: 500/300/100 → 200 net / 300 balance.
- SC-39: half-open touching appointments permitted; patient overlap denied (rule stated, backend recheck not implemented).
