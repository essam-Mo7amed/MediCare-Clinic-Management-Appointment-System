# MediCare manual walkthrough

Open `/#/review` on the UI branch. Use synthetic data in an isolated test database. The first manager account comes from the API bootstrap. Use separate browser tabs for roles and keep them open because a full reload clears the signed-in session. Review results are saved per browser and origin. Download the text report before changing ports. Add feedback beside the test ID. Keep names, credentials and medical details out of feedback.

Start with setup, then book one same-day visit and two future visits for changes and leave. Use separate appointments for no-show and arrived-but-not-seen. Leave time for the clinic notice period. If testing late, use the next clinic day. The setup and directory retirement checks should use different test accounts.

## Clinic setup

### T01 · Add a specialty

**Manager** · `#/workspace/manager/directoryAdmin`

Create a specialty with a unique name, edit its description and try adding the same name again.

**Expected** — One entry appears. Duplicate names are rejected. The specialty is available on doctor applications.

### T02 · Apply as a doctor

**Guest** · `#/access`

Create account → Doctor. Enter a new test email, display name, phone, specialty and matching passwords. Leave city blank. Try signing in.

**Expected** — The application is pending. The doctor cannot enter the workspace before approval.

### T03 · Approve or reject an application

**Manager** · `#/workspace/manager/settings`

Approve the first applicant. Use a second applicant to test rejection with a reason.

**Expected** — Only the approved doctor can sign in and appear in search.

### T04 · Edit the public doctor profile

**Manager** · `#/workspace/manager/directoryAdmin`

Select the approved doctor. Change display name, city and specialty. Save and check the directory.

**Expected** — Search uses the updated profile. Private contact fields stay hidden.

### T05 · Create a receptionist

**Manager** · `#/workspace/manager/settings`

Use Create receptionist account with a unique test email. Sign in as that user.

**Expected** — Check-in desk opens with receptionist actions.

### T06 · Publish a consultation

**Manager** · `#/workspace/manager/managerSchedule`

Choose the doctor. Set Consultation to 30 minutes, 300 EGP and Published. Save offering. Add working intervals for today and a future weekday, for example 09:00 to 17:00.

**Expected** — The patient directory shows the saved terms. Slots must fit the hours and booking notice period.

### T07 · Set breaks and vacation dates

**Manager** · `#/workspace/manager/managerSchedule`

Before booking, add a midday break inside the interval and a vacation on a spare date. Check availability, then remove the test dates.

**Expected** — Overlapping slots disappear. Removing the blocks restores otherwise eligible times.

### T08 · Inspect the doctor calendar

**Doctor** · `#/workspace/doctor/doctorSchedule`

Check the assigned appointments and personal hours, breaks, offerings and vacations. Change the calendar date and view.

**Expected** — The doctor sees their schedule and assigned visits.

## Patient booking

### T09 · Register a patient

**Guest** · `#/access`

Create account → Patient. Use a new test email and matching passwords. Sign in.

**Expected** — The patient overview opens. Check Account & profile for the linked identity.

### T10 · Browse without signing in

**Guest** · `#/directory`

Filter by name, city and specialty. Clear filters and open details and times.

**Expected** — Only active approved profiles appear. Booking needs a patient login.

### T11 · Book a visit for today

**Patient** · `#/workspace/patient/directory`

Choose a consultation and an available time today, beyond the minimum notice. Verify the fee. Try without consent, then accept and confirm once.

**Expected** — Confirmation includes a reference. Save it for check-in. If today is full, use a future date and check in on that day.

### T12 · Reschedule a future booking

**Patient** · `#/workspace/patient/appointments`

Create a second booking several days ahead. Open its details and reschedule before the cutoff.

**Expected** — The new time appears and the change history advances. The old time is available if still eligible.

### T13 · Cancel and check the cutoff

**Patient** · `#/workspace/patient/appointments`

Cancel the rescheduled booking before its cutoff. Check history. Compare the actions available for a visit inside the cutoff.

**Expected** — Cancellation is recorded once. Late changes are unavailable or rejected.

### T14 · Check slot conflicts and follow-ups

**Patient** · `#/workspace/patient/directory`

Try confirming the same slot from two patient sessions. If a follow-up offering exists, try it with an ineligible patient.

**Expected** — One slot can be booked once. A follow-up needs an eligible existing recommendation for that doctor.

## Clinic day

### T15 · Book for a patient

**Receptionist** · `#/workspace/receptionist/registration`

Find a registered patient by name or create a separate desk-only profile. Select the patient, choose a doctor and slot, capture consent and confirm.

**Expected** — The receipt identifies the intended visit. A desk-only profile does not create a patient login.

### T16 · Check in a patient

**Receptionist** · `#/workspace/receptionist/desk`

Find today’s confirmed visit by reference. Choose Check in. Open Waiting list.

**Expected** — Arrival time appears and the patient enters the queue once.

### T17 · Start a consultation

**Doctor** · `#/workspace/doctor/consultations`

Filter to waiting visits and locate the reference. Clear the filter before starting the visit.

**Expected** — The visit moves to InProgress and leaves the waiting queue.

### T18 · Save a note and prescription draft

**Doctor** · `#/workspace/doctor/clinical`

Open clinical record on the active visit. Enter synthetic symptoms, diagnosis and treatment notes. Save clinical draft. Add prescription instructions and medication fields. Save and finalize the prescription.

**Expected** — Reopening shows the saved data. The patient cannot read drafts.

### T19 · Attach a document

**Doctor** · `#/workspace/doctor/clinical`

Upload a small synthetic PNG. Verify its name before release.

**Expected** — The file starts private. An unrelated patient cannot download it.

### T20 · Complete the visit

**Doctor** · `#/workspace/doctor/consultations`

Complete the active consultation. Reopen the completed record in Notes & prescriptions.

**Expected** — The visit appears in history and a charge reflects the agreed fee.

### T21 · Release the record and prescription

**Doctor** · `#/workspace/doctor/clinical`

Finalize the record, release it, then release the attachment and finalized prescription.

**Expected** — The patient can now see the released summary, document and prescription.

### T22 · Print and download

**Patient** · `#/workspace/patient/records`

Open the released prescription. Verify patient name, doctor name, date, version and instructions. Print to PDF and download the attachment.

**Expected** — The printout matches the visit and the downloaded file matches the uploaded file.

### T23 · Amend and replace

**Doctor** · `#/workspace/doctor/clinical`

Append a correction with a reason. Prepare a replacement prescription, edit, save, finalize and release it.

**Expected** — The note retains its original text and amendment. The previous prescription stays released until its replacement is issued.

### T24 · Void a test prescription

**Doctor** · `#/workspace/doctor/clinical`

On a spare finalized or released prescription, expand Void prescription, enter a reason and confirm. Use a different record for the replacement test.

**Expected** — The selected version shows Voided. The original entry stays in the record history.

### T25 · Record missed visits

**Receptionist** · `#/workspace/receptionist/desk`

Use two spare visits. After one confirmed visit ends, record no-show. Check in the other, enter a reason and record arrived but not seen.

**Expected** — Each has its own attendance status. Neither becomes a completed consultation.

## Payments & reporting

### T26 · Collect payment

**Receptionist** · `#/workspace/receptionist/collections`

Search for the completed visit. Manage payments → record a partial amount and method. Try an overpayment, then pay the remainder.

**Expected** — The balance moves from unpaid to partially paid to paid. Excess payment is rejected.

### T27 · Reconcile the patient balance

**Patient** · `#/workspace/patient/billing`

Compare the agreed fee, payments and outstanding amount with the receipt. Check Account & profile.

**Expected** — Only this patient’s charges appear and the balance matches.

### T28 · Review collections

**Manager** · `#/workspace/manager/finance`

Filter by payment status and search for the completed visit. Open payment details.

**Expected** — Payment amount, method, time and collecting staff agree with the desk records.

### T29 · Check the dashboard and queues

**Manager** · `#/workspace/manager/operations`

Compare overview totals, Appointment desk, Appointments and Waiting list against the visits just created.

**Expected** — Counts and visit states agree for the selected dates.

### T30 · Export reports

**Manager** · `#/workspace/manager/reports`

Choose a range covering the test visits. Generate appointment activity and payment reports. Download PDF and XLSX.

**Expected** — Both exports open and agree with the displayed totals and dates.

## Leave & replacement

### T31 · Request leave

**Doctor** · `#/workspace/doctor/doctorSchedule`

Create a future confirmed visit first. Submit leave covering that date with a reason. Withdraw a separate pending request.

**Expected** — The request appears in manager review. The withdrawn request cannot be approved.

### T32 · Decide leave and review impact

**Manager** · `#/workspace/manager/managerSchedule`

Review impact and compare affected references. Supply a reason, acknowledge the impact and approve. Reject a separate pending request.

**Expected** — Approved leave blocks the affected times and creates contact work for cancelled bookings. Rejected leave leaves bookings intact.

### T33 · Record contact attempts

**Receptionist** · `#/workspace/receptionist/contact`

Open a cancellation task. Record Attempted or Unreachable. On a separate task record Declined.

**Expected** — Attempts remain visible in history. Declining closes the task without a replacement.

### T34 · Arrange a replacement

**Receptionist** · `#/workspace/receptionist/contact`

Select Accepted on an open task. Choose an eligible doctor, date and available time. Record agreement and save.

**Expected** — A replacement reference appears and the task closes. Check the linked bookings in Appointments.

### T35 · Audit contact work

**Manager** · `#/workspace/manager/contact`

Inspect open and closed contacts after the receptionist saves outcomes.

**Expected** — The manager can review outcomes and replacement references.

## Access & messages

### T36 · Recover access

**Guest** · `#/access`

With a configured test mailbox, choose Recover access. Request a code, verify it, set a new password and sign in again.

**Expected** — The new password works. Expired or reused codes fail. A mailbox is required for the successful path.

### T37 · Check notifications and reminders

**Patient** · `#/workspace/patient/inbox`

Keep Inbox open during booking changes in a second session. Check connection status, refresh and mark messages read. For a reminder, wait for the configured reminder window.

**Expected** — New messages reach the intended account. Read count updates. Reminder delivery depends on worker timing.

### T38 · Ask the assistant

**Patient** · `#/workspace/patient/home`

Open Assistant. Try the next visit and rescheduling suggestions. Ask which specialties are available and how to pay. Try the OTP help button without entering a real code. Switch roles to check staff suggestions.

**Expected** — Answers reflect the clinic directory and policy. The assistant cannot change a booking.

### T39 · Check role boundaries

**Patient** · `#/workspace/patient/profile`

While signed in as a patient, enter #/workspace/manager/settings in the same tab. Return to your workspace. Sign out and try reopening a private route.

**Expected** — The manager screen is denied. Signed-out users are directed to sign in.

### T40 · Disable and restore an account

**Manager** · `#/workspace/manager/settings`

Use a spare receptionist account in another browser. Deactivate it, try a protected action there, then activate it and sign in again.

**Expected** — The old session loses access. The restored account can sign in.

### T41 · Retire a test listing

**Manager** · `#/workspace/manager/directoryAdmin`

Use only a disposable doctor and unused specialty. Confirm deactivation and search the directory again. This operation has no undo on this screen.

**Expected** — The listing disappears. Deactivating a doctor also disables the login.
