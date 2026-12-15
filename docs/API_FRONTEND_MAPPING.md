# Backend API ↔ React frontend mapping

**Audit date: 15 December 2026.** This is a source-based contract map of the current controllers/DTOs/services and `src/`. ASP.NET Core web JSON serialization uses camelCase for ordinary DTO properties. Status reflects caller/source coverage, not a successful runtime integration test. The repository currently has an active unresolved merge with 38 unmerged paths and frontend conflict markers in the import graph; therefore `Wired` means a caller or newly added screen is present, not that the merged workspace builds. Do not resolve unrelated merge conflicts as part of this inventory.

Request/response columns list the relevant declared contract names. `—` means no body/query contract. `File` means binary download/export. Calls are made through `request()` from AuthProvider or the public `api()` transport in `src/logic/api.js`; routes marked `Needs Wiring` have no caller in the active app source. All `Needs New Page` rows below were addressed by this task's navigation additions where noted, subject to the merge blocker.

| Controller / method and route | Auth / role | Request / response fields | Frontend target / API caller | Status |
|---|---|---|---|---|
| Auth `POST /api/Auth/register-patient` | Anonymous | `PatientRegisterDto`: `FullName, Email, PhoneNumber, Password, ConfirmPassword` → `Message, UserId, PatientId` | Access / `AuthScreen` | Wired |
| Auth `POST /api/Auth/apply-doctor` | Anonymous | `DoctorRegisterDto`: `DisplayName, Email, PhoneNumber, Password, ConfirmPassword, SpecializationId, City` → `Message, UserId, DoctorId, ApprovalStatus` | Access / `AuthScreen` | Wired |
| Auth `POST /api/Auth/login` | Anonymous; 40/min IP limit | `LoginRequest`: `Email, Password` → `Message, Token, UserId, FullName, Email, Roles` | `AuthProvider.login()` | Wired |
| Auth `POST /api/Auth/forgot-password` | Anonymous | `ForgotPasswordRequest`: `Email` → `Message, RequestId, ExpiresInMinutes` | Access recovery / `AuthScreen` | Wired |
| Auth `POST /api/Auth/resend-otp` | Anonymous | `ResendOtpRequest`: `RequestId` → `Message, RequestId, ExpiresInMinutes` | Access recovery / `AuthScreen` | Wired |
| Auth `POST /api/Auth/verify-otp` | Anonymous | `VerifyOtpRequest`: `RequestId, Otp` → `Message, RequestId, ResetProof, ResetTokenExpiresInMinutes` | Access recovery / `AuthScreen` | Wired |
| Auth `POST /api/Auth/reset-password` | Anonymous | `ResetPasswordRequest`: `RequestId, ResetProof, NewPassword, ConfirmPassword` → `Message` | Access recovery / `AuthScreen` | Wired |
| Doctors `GET /api/Doctors` | Anonymous | — → `DoctorListResponse[]`: `DoctorId, DisplayName, SpecializationName, City, ProfileImageKey` | Directory, schedule selector / `directoryResults`, `ScheduleSettings` | Wired |
| Doctors `GET /api/Doctors/{id}` | Anonymous | Path `id` → `DoctorListResponse` | Doctor card details / `DoctorCard` | Wired |
| Doctors `GET /api/Doctors/search?name={name}` | Anonymous | Query `name` → `DoctorListResponse[]` | Directory filters / `directoryResults` | Wired |
| Doctors `GET /api/Doctors/by-city?city={city}` | Anonymous | Query `city` → `DoctorListResponse[]` | Directory filters / `directoryResults` | Wired |
| Doctors `GET /api/Doctors/by-specialization/{specializationId}` | Anonymous | Path `specializationId` → `DoctorListResponse[]` | Directory filters / `directoryResults` | Wired |
| Doctors `GET /api/Doctors/available?date={date}&startTime={startTime}&endTime={endTime}&typeId={typeId}` | Anonymous | Query date/time range, `typeId` default `1` → `DoctorListResponse[]` or validation error | Exact interval lookup / `AvailabilitySearch` at role `availability` | Wired · newly added |
| Doctors `PUT /api/Doctors/{id}` | Manager | `UpdateDoctorRequest`: `DisplayName, City, SpecializationId, ProfileImageKey` → success message | New Manager directory administration / `ManagerDirectoryAdmin` | Wired · newly added |
| Doctors `PUT /api/Doctors/{id}/deactivate` | Manager | Path `id`, no body → success message | New Manager directory administration / `ManagerDirectoryAdmin` | Wired · newly added |
| Specializations `GET /api/Specializations` | Anonymous | — → active specialization entities: `SpecializationId, Name, Description, IsActive` | Auth, directory, Manager directory administration / `useResource` | Wired |
| Specializations `GET /api/Specializations/{id}` | Anonymous | Path `id` → specialization entity or 404 | Manager specialization edit / `ManagerDirectoryAdmin` | Wired · newly added |
| Specializations `POST /api/Specializations` | Manager | `CreateSpecializationRequest`: `Name, Description` → created specialization entity | New Manager directory administration / `ManagerDirectoryAdmin` | Wired · newly added |
| Specializations `PUT /api/Specializations/{id}` | Manager | `CreateSpecializationRequest`: `Name, Description` → updated specialization entity | New Manager directory administration / `ManagerDirectoryAdmin` | Wired · newly added |
| Specializations `PUT /api/Specializations/{id}/deactivate` | Manager | Path `id`, no body → success message | New Manager directory administration / `ManagerDirectoryAdmin` | Wired · newly added |
| Availability `GET /api/Availability/doctor/{doctorId}?date={date}&typeId={typeId}` | Anonymous | Path `doctorId`; `DoctorAvailabilityRequest`: `Date, SlotDurationMinutes` plus `typeId` query (default `1`) → `doctorId, date, typeId, isAvailable, availableSlots[]` (`StartDateTime, EndDateTime, StartUtc, EndUtc`) | Doctor card slot picker / `DoctorCard` | Wired |
| Scheduling `GET /api/scheduling/doctor/{doctorId}/terms` | Anonymous | Path `doctorId` → `offerings[]` (`TypeId, Name, DurationMinutes, Fee, Currency, Active, termsVersion`), `NoticeHours, HorizonDays, GridMinutes, CancellationHours, TimeZoneId, today` | Doctor card, booking, contact replacement, assistant context / `useResource` | Wired |
| Scheduling `GET /api/scheduling/doctor/{doctorId}` | Manager | Path `doctorId` → `DoctorSchedule`: `DoctorId, Offerings, Hours, Breaks` and clinic policy | Schedule & leave / `ScheduleSettings` | Wired |
| Scheduling `GET /api/scheduling/mine` | Doctor | — → caller's `DoctorSchedule` | Doctor schedule / `ScheduleSettings` | Wired |
| Scheduling `PUT /api/scheduling/doctor/{doctorId}/offerings/{typeId}` | Manager | `OfferingRequest`: `DurationMinutes, Fee, Active` → `message` | Schedule & leave / `ScheduleSettings` | Wired |
| Scheduling `POST /api/scheduling/doctor/{doctorId}/breaks` | Manager | `BreakRequest`: `DayOfWeek, StartTime, EndTime` → `message` | Schedule & leave / `ScheduleSettings` | Wired |
| Scheduling `DELETE /api/scheduling/doctor/{doctorId}/breaks/{id}` | Manager | Path `doctorId, id` → `message` or 404 | Schedule & leave / `ScheduleSettings` | Wired |
| WorkingHours `GET /api/WorkingHours/doctor/{doctorId}` | Anonymous | Path `doctorId` → `WorkingHourResponse[]`: `WorkingHourId, DoctorId, DayOfWeek, DayName, StartTime, EndTime` | Schedule & leave / `ScheduleSettings` (rendered beside consolidated offerings/breaks) | Wired · newly added |
| WorkingHours `POST /api/WorkingHours/doctor/{doctorId}` | Manager | `CreateWorkingHourRequest`: `DayOfWeek, StartTime, EndTime` → `WorkingHourResponse` | Schedule & leave / `ScheduleSettings` | Wired |
| WorkingHours `PUT /api/WorkingHours/{workingHourId}` | Manager | Path `workingHourId`; `CreateWorkingHourRequest`: `DayOfWeek, StartTime, EndTime` → `WorkingHourResponse` | Schedule & leave / `ScheduleSettings` | Wired · newly added |
| WorkingHours `DELETE /api/WorkingHours/{workingHourId}` | Manager | Path `workingHourId` → success message | Schedule & leave / `ScheduleSettings` | Wired |
| DoctorVacations `GET /api/DoctorVacations/doctor/{doctorId}` | Anonymous | Path `doctorId` → `doctorVacationId, doctorId, startDate, endDate` (private `Reason` excluded) | Schedule & leave / `ScheduleSettings` | Wired |
| DoctorVacations `POST /api/DoctorVacations/doctor/{doctorId}` | Manager | `CreateDoctorVacationRequest`: `StartDate, EndDate, Reason` → `DoctorVacationResponse`: `DoctorVacationId, DoctorId, StartDate, EndDate, Reason` | Schedule & leave / `ScheduleSettings` | Wired |
| DoctorVacations `PUT /api/DoctorVacations/{vacationId}` | Manager | Path `vacationId`; `CreateDoctorVacationRequest`: `StartDate, EndDate, Reason` → `DoctorVacationResponse` | Schedule & leave / `ScheduleSettings` | Wired · newly added; update must re-enter private reason since GET omits it |
| DoctorVacations `DELETE /api/DoctorVacations/{vacationId}` | Manager | Path `vacationId` → success message | Schedule & leave / `ScheduleSettings` | Wired |
| Bookings `POST /api/bookings` | Patient | `BookingRequest`: `DoctorId, TypeId, StartUtc, TermsVersion, IdempotencyKey, Consent, Notes` → `Receipt`: `Reference, DoctorId, PatientId, Type, StartUtc, EndUtc, DurationMinutes, Fee, Currency, Policy, Status, Version` | Patient booking dialog / `BookingDialog` | Wired |
| Bookings `GET /api/bookings/{reference}` | Patient; owner-only | Path `reference` → `Receipt` | Patient appointment detail / `BookingReceipt` (added) | Wired · newly added |
| Appointments `GET /api/appointments/mine?view=&page=&status=&from=&until=` | Patient | `AppointmentFilter`: `View, Page, DoctorId, Status, From, Until, Id` → `AppointmentPage`: `Items, HasMore, TimeZoneId` | Patient appointments / `AppointmentWorkspace` | Wired |
| Appointments `GET /api/appointments/assigned?...` | Doctor | `AppointmentFilter` → `AppointmentPage` | Doctor schedule / `AppointmentWorkspace` | Wired |
| Appointments `GET /api/appointments/operations?...` | Manager or Receptionist | `AppointmentFilter` → `AppointmentPage` | Clinic operations / `AppointmentWorkspace` | Wired |
| Appointments `GET /api/appointments/{reference}/history` | Patient; owner-only | Path `reference` → `ChangeEntry[]`: `Operation, At, Reason, Before, After` | Patient appointment details / `History` | Wired |
| Appointments `GET /api/appointments/{reference}/replacement-slots?date={date}` | Patient; owner-only | Path `reference`, query `date` → `ReplacementOptions`: `Offering, Policy, TermsVersion, Slots` | Reschedule dialog / `AppointmentChangeDialog` | Wired |
| Appointments `POST /api/appointments/{reference}/cancel` | Patient; owner-only | `ChangeRequest`: `ExpectedVersion, IdempotencyKey, Reason, StartUtc, TermsVersion, Consent` → `Receipt` | Appointment changes / `AppointmentChangeDialog` | Wired |
| Appointments `POST /api/appointments/{reference}/reschedule` | Patient; owner-only | `ChangeRequest` → `Receipt` | Appointment changes / `AppointmentChangeDialog` | Wired |
| Desk `GET /api/desk/patients?q={q}` | Receptionist | Required query `q` → `DeskPatient[]`: `Id, Name, Phone, Email` | Registration & booking / `RegisterAndBook` | Wired |
| Desk `POST /api/desk/patients` | Receptionist | `RegisterProfile`: `Name, Phone, Email` → `DeskPatient` | Registration & booking / `RegisterAndBook` | Wired |
| Desk `POST /api/desk/patients/{id}/bookings` | Receptionist | Path patient `id`; `BookingRequest` → `Receipt` | Assisted booking / `BookingDialog` | Wired |
| Desk `GET /api/desk/visits?date={date}&waiting={bool}` | Doctor, Receptionist, Manager; Doctor scoped to self | Query `Date, Waiting` → `ClinicDay`: `Now, Day, TimeZoneId, Items[]` (`Reference, DoctorId, Doctor, Patient, Scheduled, End, Status, Version, Arrival, Started, Finished`) | Desk, waiting list, consultations / `ClinicDay` | Wired |
| Desk `POST /api/desk/visits/{reference}/attendance/{actionName}` for `check-in`, `no-show`, `arrived-not-seen` | Receptionist | `AttendanceInput`: `ExpectedVersion, Reason` → `Receipt` | Check-in desk / `ClinicDay` | Wired · route-template overlap caveat below |
| Desk `POST /api/desk/visits/{reference}/consultation/{actionName}` for `start`, `complete` | Doctor | `AttendanceInput` → `Receipt` | Consultations / `ClinicDay` | Wired · route-template overlap caveat below |
| Desk `POST /api/desk/visits/{reference}/check-in` | Receptionist | `AttendanceInput` → `Receipt` | Check-in desk / `ClinicDay` | Wired |
| Desk `POST /api/desk/visits/{reference}/no-show` | Receptionist | `AttendanceInput` → `Receipt` | Check-in desk / `ClinicDay` | Wired |
| Desk `POST /api/desk/visits/{reference}/arrived-not-seen` | Receptionist | `AttendanceInput` → `Receipt` | Check-in desk / `ClinicDay` | Wired |
| Desk `POST /api/desk/visits/{reference}/start` | Doctor | `AttendanceInput` → `Receipt` | Consultations / `ClinicDay` | Wired |
| Desk `POST /api/desk/visits/{reference}/complete` | Doctor | `AttendanceInput` → `Receipt` | Consultations / `ClinicDay` | Wired |
| Encounter `GET /api/clinical/visits/{reference}` | Doctor | Path `reference` → `{ visit: AppointmentId, DoctorId, PatientId, Status; record: MedicalRecordDto|null; history: MedicalRecordDto[] }` | Assigned consultations / `ClinicDay` then `ClinicalWorkspace` | Wired |
| Clinical `GET /api/clinical/appointments/{appointmentId}/record` | Doctor; assigned visit | Path `appointmentId` → `MedicalRecordDto` | Clinical encounter editor / `ClinicalWorkspace` (added explicit call) | Wired |
| Clinical `PUT /api/clinical/appointments/{appointmentId}/record` | Doctor; assigned visit | `MedicalRecordInput`: `ExpectedVersion, Symptoms, Diagnosis, TreatmentNotes` → `MedicalRecordDto` | Clinical editor / `ClinicalWorkspace`, `ClinicalNoteEditor` | Wired |
| Clinical `POST /api/clinical/appointments/{appointmentId}/record/finalize` | Doctor; assigned visit | `MedicalRecordTransitionInput`: `ExpectedVersion` → `MedicalRecordDto` | Clinical editor / `ClinicalNoteEditor` | Wired |
| Clinical `POST /api/clinical/appointments/{appointmentId}/record/release` | Doctor; assigned visit | `MedicalRecordTransitionInput` → `MedicalRecordDto` | Clinical editor / `ClinicalNoteEditor` | Wired |
| Clinical `POST /api/clinical/appointments/{appointmentId}/record/amendments` | Doctor; assigned visit | `MedicalRecordAmendmentInput`: `ExpectedVersion, Reason, Symptoms, Diagnosis, TreatmentNotes` → `MedicalRecordDto` | Clinical editor / `ClinicalNoteEditor` | Wired |
| Clinical `GET /api/clinical/patients/me/records` | Patient; owner-only | — → `MedicalRecordDto[]` (`Id, AppointmentId, PatientId, DoctorId, Symptoms, Diagnosis, TreatmentNotes, Status, Version, CreatedUtc, UpdatedUtc, FinalizedUtc, ReleasedUtc, Amendments, Documents, Prescriptions`) | Patient record hub / `PatientRecordsHub` | Wired |
| Clinical `GET /api/clinical/patients/me/records/{appointmentId}` | Patient; owner/released-only | Path `appointmentId` → `MedicalRecordDto` | Patient record detail / `PatientRecordsHub` (added explicit call) | Wired |
| Clinical `GET /api/clinical/patients/{patientId}/history` | Doctor; authorized care relationship | Path `patientId` → `MedicalRecordDto[]` | Clinical encounter history / `ClinicalWorkspace` | Wired |
| Clinical `POST /api/clinical/appointments/{appointmentId}/documents` | Doctor; assigned visit | Multipart field `file` → `ClinicalDocumentDto`: `Id, FileName, ContentType, Length, Status, CreatedUtc, ReleasedUtc` | Clinical editor / `ClinicalWorkspace` | Wired |
| Clinical `POST /api/clinical/appointments/{appointmentId}/documents/{id}/release` | Doctor; assigned visit | Path `appointmentId, id`; no body → `ClinicalDocumentDto` | Clinical editor / `ClinicalWorkspace` | Wired |
| Clinical `GET /api/clinical/documents/{id}/download` | Doctor or owning Patient | Path `id` → File | Clinical editor and patient records / `ClinicalWorkspace`, `PatientRecordsHub` | Wired |
| Clinical `PUT /api/clinical/appointments/{appointmentId}/prescription` | Doctor; assigned visit | `PrescriptionDraftInput`: `VersionId, ExpectedRevision, Instructions, Items[]` (`MedicationName, Dosage, Frequency, Instructions`) → `PrescriptionVersionDto` | Clinical editor / `PrescriptionEditor` | Wired |
| Clinical `POST /api/clinical/appointments/{appointmentId}/prescription/finalize` | Doctor; assigned visit | `PrescriptionTransitionInput`: `VersionId, ExpectedRevision, Reason` → `PrescriptionVersionDto` | Clinical editor / `PrescriptionEditor` | Wired |
| Clinical `POST /api/clinical/appointments/{appointmentId}/prescription/release` | Doctor; assigned visit | `PrescriptionTransitionInput` → `PrescriptionVersionDto` | Clinical editor / `PrescriptionEditor` | Wired |
| Clinical `POST /api/clinical/appointments/{appointmentId}/prescription/supersede` | Doctor; assigned visit | `PrescriptionTransitionInput` → `PrescriptionVersionDto` | Clinical editor / `PrescriptionEditor` | Wired |
| Clinical `POST /api/clinical/appointments/{appointmentId}/prescription/void` | Doctor; assigned visit | `PrescriptionTransitionInput` → `PrescriptionVersionDto` | Clinical editor / `PrescriptionEditor` | Wired |
| Clinical `GET /api/clinical/patients/me/prescriptions` | Patient; owner/released-only | — → `PrescriptionVersionDto[]`: `Id, Version, Revision, Status, Instructions, VoidReason, CreatedUtc, FinalizedUtc, ReleasedUtc, Items, PatientName, DoctorName` | Patient record hub / `PatientRecordsHub` | Wired |
| Clinical `GET /api/clinical/prescriptions/{versionId}/print` | Doctor or owning Patient | Path `versionId` → `PrescriptionVersionDto` | Patient print preview / `PatientRecordsHub` | Wired |
| Leave `GET /api/leave` | Manager | — → `LeaveView[]`: `Id, DoctorId, Doctor, StartUtc, EndUtc, TimeZoneId, Reason, State, Version, CreatedUtc` | Schedule & leave / `LeaveRequests` | Wired |
| Leave `GET /api/leave/mine` | Doctor | — → `LeaveView[]` | Schedule & leave / `LeaveRequests` | Wired |
| Leave `POST /api/leave` | Doctor | `SubmitLeave`: `LocalStart, LocalEnd, Reason` → `LeaveView` | Schedule & leave / `LeaveRequests` | Wired |
| Leave `GET /api/leave/{id}/impact` | Manager | Path `id` → `LeaveImpact`: `Revision, Appointments, Count` | Schedule & leave / `LeaveRequests` | Wired |
| Leave `GET /api/leave/{id}/history` | Manager or owning Doctor | Path `id` → `LeaveTransition[]`: `Version, Actor, State, Reason, At` | Schedule & leave / `LeaveRequests` | Wired |
| Leave `POST /api/leave/{id}/approve` | Manager | `LeaveDecision`: `ExpectedVersion, Reason, ImpactRevision, Acknowledge` → `LeaveView` | Schedule & leave / `LeaveRequests` | Wired |
| Leave `POST /api/leave/{id}/reject` | Manager | `LeaveDecision` → `LeaveView` | Schedule & leave / `LeaveRequests` | Wired |
| Leave `POST /api/leave/{id}/withdraw` | Requesting Doctor or Manager for approved leave | `LeaveDecision` → `LeaveView` | Schedule & leave / `LeaveRequests` | Wired |
| ContactTasks `GET /api/contact-tasks?closed={bool}&page={page}` | Manager or Receptionist | Query `closed` default false, `page` default 1 → `ContactItem[]`: `Id, LeaveId, OriginalReference, Patient, Phone, Email, DoctorId, Doctor, TypeId, Type, OriginalStart, State, Version, CreatedUtc, ResolvedUtc, ReplacementReference` | Contact work / `ContactWork` | Wired |
| ContactTasks `GET /api/contact-tasks/{id}/attempts` | Manager or Receptionist | Path `id` → `AttemptView[]`: `Version, Actor, Channel, Outcome, Notes, At` | Contact work / `ContactWork` | Wired |
| ContactTasks `POST /api/contact-tasks/{id}/attempts` | Receptionist | `ContactRequest`: `ExpectedVersion, OperationKey, Channel, Outcome, Notes, StartUtc, TermsVersion, Agreement, ReplacementDoctorId` → `ContactResult`: `Version, State, ReplacementReference` | Contact work / `ContactWork` | Wired |
| ContactTasks `GET /api/contact-tasks/related/{reference}` | Patient; owner-only | Path `reference` → related `Guid[]` | Patient appointment details / `RelatedBookings` | Wired |
| Finance `GET /api/finance/charges?status=&q=&from=&until=&page=` | Receptionist or Manager | Query `Status, Q, From, Until, Page` → `ChargeSummary[]`: `AppointmentId, Reference, PatientId, PatientName, DoctorId, DoctorName, TypeName, LocalStart, CompletedUtc, Fee, Currency, TotalPaid, OutstandingBalance, PaymentStatus` | Collections / `CollectionsWorkspace` | Wired |
| Finance `GET /api/finance/charges/{reference}` | Receptionist, Manager, or owning Patient | Path `reference` → `ChargeDetail`: `Charge, Payments[]` (`Id, Amount, Currency, Method, RecordedUtc, RecordedBy, Note`) | Collections / `CollectionsWorkspace`; patient billing / `PatientBilling` | Wired |
| Finance `POST /api/finance/charges/{reference}/payments` | Receptionist or Manager | `RecordPaymentRequest`: `Amount, Method, IdempotencyKey, Note` → `RecordPaymentResult`: `Payment, Charge` | Collections / `CollectionsWorkspace` | Wired |
| Finance `GET /api/finance/payments?from=&until=&method=&q=&page=` | Receptionist or Manager | Query `From, Until, Method, Q, Page` → `PaymentHistoryItem[]`: `Id, AppointmentReference, PatientName, DoctorName, Amount, Currency, Method, RecordedUtc, RecordedBy, Note` | Collections / `CollectionsWorkspace` | Wired |
| Finance `GET /api/finance/mine` | Patient | — → `PatientFinanceOverview`: `TotalCharged, TotalPaid, TotalOutstanding, Currency, Charges` | Billing and profile / `PatientBilling`, `AccountProfile` | Wired |
| Manager `POST /api/Manager/create-receptionist` | Manager | `CreateReceptionistRequest`: `FullName, Email, Password, PhoneNumber` → `message, userId, fullName, email, role, errors?` | Staff settings / `ManagerStaffAdmin` | Wired |
| Manager `GET /api/Manager/doctor-applications/pending` | Manager | — → doctor application fields `DoctorId, DisplayName, Email, PhoneNumber, Specialization, CreatedAt, ApprovalStatus` | Staff settings / `ManagerStaffAdmin` | Wired |
| Manager `PUT /api/Manager/doctor-applications/{doctorId}/decision` | Manager | `DoctorApplicationDecisionRequest`: `IsApproved, RejectionReason` → `message, doctorId, doctorName, approvalStatus, reviewedAt, reviewedBy, rejectionReason` | Staff settings / `ManagerStaffAdmin` | Wired |
| Administration `GET /api/Manager/users?role=&active=&q=` | Manager | Query `Role, Active, Q` → `AdminUserItem[]`: `UserId, FullName, Email, PhoneNumber, Roles, IsActive, CreatedAt, DoctorId, DoctorApprovalStatus, PatientId` | Staff settings / `ManagerStaffAdmin` | Wired |
| Administration `PUT /api/Manager/users/{userId}/status` | Manager | `UpdateUserStatusRequest`: `IsActive` → `userId, isActive, message` | Staff settings / `ManagerStaffAdmin` | Wired |
| Administration `GET /api/Manager/dashboard?from=&until=` | Manager | Query `From, Until` (`DateOnly?`) → `DashboardSummary`: patient/doctor/reception counts, appointment/payments totals, currency/timezone/date range, chart series | Overview / `ManagerOverview` | Wired |
| Administration `GET /api/Manager/reports/appointments?from=&until=` | Manager | Query `From, Until` → `ReportData<AppointmentReportRow>` (`FromDate, UntilDate, TimeZoneId, Rows[]`) | Reports / `ManagerReports` | Wired |
| Administration `GET /api/Manager/reports/payments?from=&until=` | Manager | Query `From, Until` → `ReportData<PaymentReportRow>` | Reports / `ManagerReports` | Wired |
| Administration `GET /api/Manager/reports/appointments/export?format={pdf|xlsx}&from=&until=` | Manager | Required query `Format`, optional `From, Until` → File | Reports / `ManagerReports` | Wired |
| Administration `GET /api/Manager/reports/payments/export?format={pdf|xlsx}&from=&until=` | Manager | Required query `Format`, optional `From, Until` → File | Reports / `ManagerReports` | Wired |
| Notifications `GET /api/notifications?unreadOnly={bool}&page={page}` | Authenticated any role | Query `UnreadOnly` default false, `Page` default 1 → `NotificationInboxPage`: `UnreadCount, Items[]`; item `Id, Type, Title, Message, AppointmentReference, CreatedUtc, IsRead, ReadUtc, EmailStatus, SmsStatus` | Notification provider / `NotificationProvider`, inbox / `NotificationsInbox` | Wired |
| Notifications `POST /api/notifications/{id}/read` | Authenticated any role; own notification | Path `id` → `item, unreadCount` | Inbox / `NotificationProvider.markRead()` | Wired |
| Notifications `POST /api/notifications/read-all` | Authenticated any role | — → `unreadCount` | Inbox / `NotificationProvider.markAllRead()` | Wired |
| Assistant `POST /api/assistant/ask` | Any authenticated role; 20/min IP limit | `AssistantQuestionRequest`: `Message` (1–500 chars) → `AssistantReply`: `Answer, Mode, IsFallback, Refused, Disclaimer` | Dedicated Assistant route / `ClinicAssistant` (added); `apiRoutes.assistant.ask` | Wired · newly promoted from transient panel |
| SignalR `GET /api/hubs/notifications` (WebSocket negotiate/connect) | Authenticated; JWT `access_token`; per-user recipient routing | Server event `NotificationReceived(NotificationView)`; no client-invokable hub methods | Notification provider / SignalR connection | Wired |
| Program health `GET /api/health/ready` | Anonymous | — → readiness status / HTTP 200 or 503 | Operations health probe, not user workspace | No UI required |
| Development Swagger `/swagger` and `/swagger/v1/swagger.json` | Development only | OpenAPI document/UI | Developer tooling | No UI feature required |

## DTO and nested response property reference

Property names below are C# declarations; the web JSON policy emits camelCase. This appendix completes the nested fields summarized in the endpoint rows.

### Authentication, profiles and directory

- `PatientRegisterDto`: `FullName, Email, PhoneNumber, Password, ConfirmPassword`.
- `DoctorRegisterDto`: `DisplayName, Email, PhoneNumber, Password, ConfirmPassword, SpecializationId, City`.
- `LoginRequest`: `Email, Password`; login result: `Message, Token, UserId, FullName, Email, Roles`.
- `ForgotPasswordRequest`: `Email`; `ResendOtpRequest`: `RequestId`; `VerifyOtpRequest`: `RequestId, Otp`; verify result: `Message, RequestId, ResetProof, ResetTokenExpiresInMinutes`; `ResetPasswordRequest`: `RequestId, ResetProof, NewPassword, ConfirmPassword`.
- Recovery acknowledgement: `Message, RequestId, ExpiresInMinutes`; registration results: patient `Message, UserId, PatientId`, doctor `Message, UserId, DoctorId, ApprovalStatus`.
- `CreateReceptionistRequest`: `FullName, Email, Password, PhoneNumber`; `DoctorApplicationDecisionRequest`: `IsApproved, RejectionReason`; `UpdateDoctorRequest`: `DisplayName, City, SpecializationId, ProfileImageKey`; `CreateSpecializationRequest`: `Name, Description`.
- `DoctorListResponse`: `DoctorId, DisplayName, SpecializationName, City, ProfileImageKey`.
- `WorkingHourResponse`: `WorkingHourId, DoctorId, DayOfWeek, DayName, StartTime, EndTime`; `CreateWorkingHourRequest`: `DayOfWeek, StartTime, EndTime`.
- `DoctorVacationResponse`: `DoctorVacationId, DoctorId, StartDate, EndDate, Reason`; `CreateDoctorVacationRequest`: `StartDate, EndDate, Reason`. Public vacation GET deliberately returns only `DoctorVacationId, DoctorId, StartDate, EndDate`.
- `DoctorAvailabilityRequest`: `Date, SlotDurationMinutes`; `DoctorAvailabilityResponse` (unused by the controller): `DoctorId, Date, IsAvailable, AvailableSlots[]`, each `StartDateTime, EndDateTime`.
- `OfferingRequest`: `DurationMinutes, Fee, Active`; `BreakRequest`: `DayOfWeek, StartTime, EndTime`.

### Booking, appointments, schedule and operations

- `BookingRequest`: `DoctorId, TypeId, StartUtc, TermsVersion, IdempotencyKey, Consent, Notes`.
- `Receipt`: `Reference, DoctorId, PatientId, Type, StartUtc, EndUtc, DurationMinutes, Fee, Currency, Policy, Status, Version`.
- `ClinicPolicy`: `Id, TimeZoneId, Currency, GridMinutes, NoticeHours, HorizonDays, CancellationHours`; `Term`: `TypeId, Name, DurationMinutes, Fee, Currency, Active`; `WeeklyInterval`: `Id, DayOfWeek, StartTime, EndTime`; `Slot`: `StartDateTime, EndDateTime, StartUtc, EndUtc`; `DoctorSchedule`: `DoctorId, Offerings, Hours, Breaks`.
- `AppointmentFilter`: `View, Page, DoctorId, Status, From, Until, Id`; `AppointmentPage`: `Items, HasMore, TimeZoneId`.
- `AppointmentItem`: `Id, Reference, Doctor, Specialization, Patient, Status, LocalStart, LocalEnd, StartUtc, EndUtc, Type, Fee, Currency, DurationMinutes, Version, CanChange, CutoffHours`.
- `ChangeRequest`: `ExpectedVersion, IdempotencyKey, Reason, StartUtc, TermsVersion, Consent`; `ChangeEntry`: `Operation, At, Reason, Before, After`; `ReplacementOptions`: `Offering, Policy, TermsVersion, Slots`.
- `RegisterProfile`: `Name, Phone, Email`; `DeskPatient`: `Id, Name, Phone, Email`; `AttendanceInput`: `ExpectedVersion, Reason`.
- `ClinicDay`: `Now, Day, TimeZoneId, Items`; `DeskVisit`: `Reference, DoctorId, Doctor, Patient, Scheduled, End, Status, Version, Arrival, Started, Finished`.

### Clinical and assistant

- `AssistantQuestionRequest`: `Message`; `AssistantReply`: `Answer, Mode, IsFallback, Refused, Disclaimer`.
- `MedicalRecordInput`: `ExpectedVersion, Symptoms, Diagnosis, TreatmentNotes`; `MedicalRecordTransitionInput`: `ExpectedVersion`; `MedicalRecordAmendmentInput`: `ExpectedVersion, Reason, Symptoms, Diagnosis, TreatmentNotes`.
- `MedicalRecordDto`: `Id, AppointmentId, PatientId, DoctorId, Symptoms, Diagnosis, TreatmentNotes, Status, Version, CreatedUtc, UpdatedUtc, FinalizedUtc, ReleasedUtc, Amendments, Documents, Prescriptions`.
- `MedicalRecordAmendmentDto`: `Version, Reason, Symptoms, Diagnosis, TreatmentNotes, CreatedUtc`.
- `ClinicalDocumentDto`: `Id, FileName, ContentType, Length, Status, CreatedUtc, ReleasedUtc`.
- `PrescriptionDraftInput`: `VersionId, ExpectedRevision, Instructions, Items`; `PrescriptionItemInput`: `MedicationName, Dosage, Frequency, Instructions`; `PrescriptionTransitionInput`: `VersionId, ExpectedRevision, Reason` (reason optional).
- `PrescriptionVersionDto`: `Id, Version, Revision, Status, Instructions, VoidReason, CreatedUtc, FinalizedUtc, ReleasedUtc, Items, PatientName, DoctorName`; prescription item: `MedicationName, Dosage, Frequency, Instructions`.

### Leave, contact, finance, administration and notifications

- `SubmitLeave`: `LocalStart, LocalEnd, Reason`; `LeaveDecision`: `ExpectedVersion, Reason, ImpactRevision, Acknowledge`; `LeaveView`: `Id, DoctorId, Doctor, StartUtc, EndUtc, TimeZoneId, Reason, State, Version, CreatedUtc`.
- `LeaveImpact`: `Revision, Appointments, Count`; each `ImpactRow`: `AppointmentId, Reference, Patient, Status, Version, StartUtc, EndUtc, LocalStart, LocalEnd, Manual`; `LeaveTransition`: `Version, Actor, State, Reason, At`.
- `ContactRequest`: `ExpectedVersion, OperationKey, Channel, Outcome, Notes, StartUtc, TermsVersion, Agreement, ReplacementDoctorId`; `ContactItem`: `Id, LeaveId, OriginalReference, Patient, Phone, Email, DoctorId, Doctor, TypeId, Type, OriginalStart, State, Version, CreatedUtc, ResolvedUtc, ReplacementReference`; `AttemptView`: `Version, Actor, Channel, Outcome, Notes, At`; `ContactResult`: `Version, State, ReplacementReference`.
- `RecordPaymentRequest`: `Amount, Method, IdempotencyKey, Note`; `ChargeSummary`: `AppointmentId, Reference, PatientId, PatientName, DoctorId, DoctorName, TypeName, LocalStart, CompletedUtc, Fee, Currency, TotalPaid, OutstandingBalance, PaymentStatus`.
- `ChargeDetail`: `Charge, Payments`; `PaymentEntry`: `Id, Amount, Currency, Method, RecordedUtc, RecordedBy, Note`; `RecordPaymentResult`: `Payment, Charge`; `PatientFinanceOverview`: `TotalCharged, TotalPaid, TotalOutstanding, Currency, Charges`; `PaymentHistoryItem`: `Id, AppointmentReference, PatientName, DoctorName, Amount, Currency, Method, RecordedUtc, RecordedBy, Note`.
- `UpdateUserStatusRequest`: `IsActive`; `AdminUserItem`: `UserId, FullName, Email, PhoneNumber, Roles, IsActive, CreatedAt, DoctorId, DoctorApprovalStatus, PatientId`.
- `DashboardSummary`: `TotalPatients, ApprovedDoctors, ActiveReceptionists, TodaysAppointments, CompletedConsultations, CancelledAppointments, NoShows, TotalRecordedPayments, OutstandingBalances, Currency, TimeZoneId, FromDate, UntilDate, AppointmentsOverTime, StatusDistribution, PaymentsOverTime`.
- `ReportData<T>`: `FromDate, UntilDate, TimeZoneId, Rows`; appointment report row: `Reference, LocalStart, PatientName, DoctorName, TypeName, Status, AgreedFee, Currency`; payment report row: `PaymentId, AppointmentReference, RecordedUtc, LocalRecorded, PatientName, DoctorName, Amount, Currency, Method, RecordedBy, Note`.
- `NotificationInboxPage`: `UnreadCount, Items`; `NotificationView`: `Id, Type, Title, Message, AppointmentReference, CreatedUtc, IsRead, ReadUtc, EmailStatus, SmsStatus`.
- `UpdateUserStatusRequest` is the body for account activation/deactivation; its response has `userId, isActive, message`. The manager receptionist creation response has `message, userId, fullName, email, role, errors?`.

### Declared but currently unused DTOs

- `AppointmentResponse`: `AppointmentId, DoctorId, PatientId, StartDateTime, EndDateTime, Status, Notes`; `CreateAppointmentRequest`: `DoctorId, PatientId, StartDateTime, EndDateTime, Notes`.
- `DoctorAvailabilityResponse` and `AvailableTimeSlot` are declared but not returned by `AvailabilityController`; the actual response is the anonymous object and `Slot` detailed in the endpoint table.

## Shared filter and non-endpoint notes

- `ScheduleWriteFilter` is not a route. It wraps schedule write requests in the existing doctor schedule lock/transaction checks.
- `AppointmentResponse`, `CreateAppointmentRequest`, `DoctorAvailabilityResponse`, and `AvailableTimeSlot` DTOs are not consumed by a current controller action.
- The current `DeskController` source contains both regex-constrained attendance/consultation routes and the five explicit action routes. These overlap in the effective route templates and differ from the documented prior Swagger conflict fix. Confirm and reconcile with the merge owner before runtime Swagger verification.
- The dedicated availability finder calls `/api/Doctors/available` for an exact doctor interval. It is an availability check only and does not book; the per-doctor date slot picker separately calls `/api/Availability`.
- DoctorVacation GET intentionally excludes `Reason`, while writes require the DTO's `Reason` to retain/update it. The UI update form warns that it cannot prefill the private reason and will clear it when left blank.

## Changes in this integration pass

- Dedicated role navigation entry for Clinic Assistant, with top-bar navigation, token-based conversation thread, quick prompts, loading indicator, cancellation on unmount/new conversation, retry, and safety-mode labels.
- Role-specific exact-interval doctor availability search; Manager specialization detail and standalone working-hour list reads.
- New Manager directory administration screen for active specializations and approved doctor profiles; includes create/update/deactivate and doctor update/deactivate endpoints.
- Working-hour update endpoint is now exposed from schedule settings. Vacation update and reason fields are surfaced with the API's deliberate privacy projection documented.
- Patient expanded appointment details read the original booking receipt. Doctor clinical encounter uses the explicit `/record` route and patient released-record details call their own detail route and prescriptions/print contracts.

## Verification limitation

The active Git merge includes unresolved conflict markers in `App.jsx`'s import tree and pre-existing unmerged files. Do not treat builds, lint, or browser acceptance as passing until the owner resolves the merge. Run the normal frontend test/lint/build checks after the merge is safely resolved; no database or migration operation is needed for these UI changes.
