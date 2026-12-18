# MediCare — Implementation Progress & Handoff Tracker

Last Updated: 2026-12-11

## Refactored Simplified Architecture (Completed & Verified)
- [x] **No Paid Messaging**: Zero outbound templates, reminders, Twilio calls, or background scheduled sends; `WhatsAppCloudService` and `MockWhatsAppService` only reply inside an open 24h inbound session (`WhatsAppConversation.IsWindowOpen()`).
- [x] **3 Roles (`AppRoles`)**: `Admin`, `Doctor`, `Reception` (`Patient` account role removed; patients never log in and are keyed by `+20` `Patient.Phone` with `IsPhoneVerified` and optional `GuardianPatientId`).
- [x] **Simplified Domain & Schema (`20261211140337_RefactorSimplifiedSchema`)**:
  - Merged `MedicalRecord` + `VoiceNote` -> `Visit` (with optional `Diagnosis`, `Notes`, `VoiceNotePath`, `Attachments`, `Prescriptions`).
  - Renamed `Vacation` -> `TimeOff` (`TimeOffs` table).
  - Removed `Specialty` table & `Doctor.ConsultationFee` (`Doctor.Specialty` is free text; price & `Duration` live on `Service`).
  - Removed `QueueTicket`, `NoShowPrediction`, `Payment`, `InvoiceLine`, `Expense`, `FamilyLink`, `PhoneAccount`, `AIChatSession`, `AIToolCall`, `Reminder`, `MessageTemplate`, `ConfirmationResponse`, `DoctorDelay`, `FollowUpPlan`, `Notification`, `WaitingListEntry`.
  - Simplified `Invoice` to 1 row per appointment (`Total`, `Paid`, `Remaining`, `Method`, `Status`, `IssuedAt`, `PaidAt`).
  - Added doctor-controlled deposit settings on `ClinicSettings` (`DepositEnabled`, `DepositPercent`, `CashInstructions`, `VodafoneCashInstructions`, `InstaPayInstructions`, `BankTransferInstructions`) and deposit fields on `Appointment` (`DepositAmount`, `DepositStatus`, `WaivedByUserId`, `DepositMethod`, `CheckedInAt`, `VerificationCode`).
- [x] **Database (`MediCareDB`) — 26 Active Tables (+ 1 ignored `eg_drugs` + `__EFMigrationsHistory`)**:
  - **16 Domain tables**: `Doctors`, `Receptionists`, `Patients`, `Services`, `WorkingHours`, `TimeOffs`, `Appointments`, `Visits`, `Attachments`, `Prescriptions`, `PrescriptionItems`, `Invoices`, `WhatsAppConversations`, `WhatsAppMessages`, `ClinicSettings`, `AuditLogs`.
  - **7 ASP.NET Identity tables**: `AspNetRoles`, `AspNetUsers`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`.
  - **3 Excluded-from-Migrations Drug tables**: `DosageForms`, `DrugBrands`, `Drugs` (plus ignored `eg_drugs`).
- [x] **Verification**:
  - `dotnet build MediCare.sln -p:RazorCompileOnBuild=true`: **0 Warning(s), 0 Error(s)**.
  - `dotnet ef migrations has-pending-model-changes`: **No changes have been made to the model since the last migration.**
  - Live HTTP smoke test: `/`, `/book`, `/Account/Login` all returned **200**.

## Reception Flow Additions (Completed & Verified)
- [x] **Auto-Suggested `StartAt` on Reception QuickBook (`IAppointmentService.GetNextSuggestedStartAsync`)**:
  - Pre-fills `StartAt` with the next free start instead of `DateTime.Now` (`LastStartAt + Duration(LastAppointment.Service)` when appointments exist on the day; next available `WorkingHour` slot when none exist; never inside `TimeOff`, breaks, or overlapping active appointments).
  - Dynamically refreshes via `/Reception/Dashboard/GetSuggestedStart` when Doctor, Date, or Service changes while remaining manually editable.
- [x] **Atomic Payment on Reception Visit Creation**:
  - Added optional `Invoice.Note` (`nvarchar(500)`) via migration `20261211204541_AddInvoiceNote`.
  - Added `Amount` (pre-filled from selected `Service.Price`), `Method` (`Cash`, `VodafoneCash`, `InstaPay`, `BankTransfer`), and optional `Note` to `QuickBookVm`, `QuickBook.cshtml`, and `BookAppointmentDto`.
  - `AppointmentService.BookAsync` executes inside a database transaction (`BeginTransactionAsync` / `CommitTransactionAsync`), creating `Appointment` + `Invoice` (`Total`, `Paid`, `Remaining = Total - Paid`, `Method`, `PaidAt`, `Note`, `Status`) atomically for Reception bookings while keeping WhatsApp & Website bookings unpaid at creation.
  - Reception `Index` displays invoice status, remaining balances, optional notes, and row-level `"تحصيل المتبقي"` collection via `RecordPayment`; all Reception actions log to `AuditLogs` via `IAuditService`.
- [x] **Centralized 12-Hour Arabic Time Formatting (`ArabicTimeFormatter` & `TimeHtmlHelperExtensions`)**:
  - `ArabicTimeFormatter` and `@Html.FormatTime12(...)` / `@Html.FormatDateTime12(...)` format all UI times (Reception Dashboard, QuickBook suggestion/slots, Doctor List, Visit Screen, Patient Details/Invoices, WorkingHours, Vacations, AuditLogs, Public Confirmation, and Prescription PDF) as 12-hour `ص` / `م` (e.g., `1:25 م`), while keeping stored DB values and `/api/slots` unchanged.
- [x] **One-Step Doctor Visit Entry & Exit Lock**:
  - `بدء الكشف` transitions via `StartVisitAsync` (`InProgress`) straight to `/Doctor/Visit` with `ViewData["HideNavigation"] = true` (sidebar & topbar hidden), `beforeunload` accidental close/refresh warning, and only `إنهاء الزيارة` (`Completed`) or `إلغاء الزيارة` (`Cancelled`) exits.
- [x] **Reception Demographics / Chronic Diseases & Per-Visit Vitals (`20261211211822_AddVisitVitals`)**:
  - Added nullable `BloodPressureSystolic`, `BloodPressureDiastolic`, `BloodSugar`, and `TemperatureC` on `Appointment` (plus nullable `Patient.Gender`, `ChronicConditions`).
  - Collected optionally on Reception `QuickBook` and displayed read-only to the Doctor in the Visit side panel (`لا يوجد أمراض مزمنة` when blank, and blank vitals omitted; editable chronic/allergy form removed from Doctor Visit screen).

## Patient Age, Name+Phone Identity & One-Click Visit Corrections (Completed & Verified)
- [x] **`Age` Instead of `BirthDate` (`20261211213957_ReplaceBirthDateWithAge`)**:
  - Replaced `DateOnly? BirthDate` and `CalculateAge()` on `Patient` with nullable `int? Age` (`0..120`), dropping `BirthDate` and adding `Age` (`int NULL`) via migration `20261211213957_ReplaceBirthDateWithAge`.
  - Removed the date picker from Reception `QuickBook` and `PatientDetails`, replacing it with numeric `Age` (`السن`, `0..120`); Doctor side panel, Patient lists, and `QuestPdfService` display stored `Age` directly without calculation.
- [x] **Patient Identification by `(FullName, Phone)` + Search/Pickers & WhatsApp Bot Name Prompt**:
  - Updated `AppointmentService.ResolvePatientAsync` to match existing patients by normalized `Phone` AND trimmed case-insensitive `FullName` (different names on the same phone create separate `Patient` rows; same name + same phone reuses the existing row).
  - Kept `IsPhoneVerified` synchronized at the phone level across every `Patient` sharing a phone number (`ConfirmByVerificationCodeAsync`, `ResolvePatientAsync`, `UpdatePatient`).
  - Updated `BotFlowEngine` booking flow to prompt for the patient's full name (`"أدخل اسم المريض بالكامل:"` in step `"name"`) and display patient name first across `"موعدي"` and `"إلغاء موعد"`, while fixing `"إلغاء"` routing during active booking steps.
  - Updated Reception & Doctor lists, search bars (`SearchPatients`, `LookupPatientByPhone`, Reception/Doctor `Patients`, Doctor `Index`), and payment dropdowns (`#rpAppointmentSelect`) to display patient name first and phone second and search by both name and phone.
- [x] **One-Click `بدء الكشف` Straight Into Open Visit**:
  - Added an `isStartingVisit` guard before SignalR `QueueUpdated` `location.reload()` on `Doctor/Dashboard/Index.cshtml` so submitting `بدء الكشف` completes its POST -> `InProgress` -> `302` redirect cleanly to `/Doctor/Visit?appointmentId=...` without SignalR aborting navigation.
  - Removed the secondary `عرض الزيارة` / `متابعة الزيارة` link for `InProgress` rows on `Doctor/Dashboard/Index.cshtml` (kept `بدء الكشف` POST form for `Pending`/`Confirmed`/`CheckedIn`/`InProgress` and `عرض الزيارة` only for `Completed`), keeping focus mode, `beforeunload` prompt, and `إنهاء الزيارة` / `إلغاء الزيارة` exits.

## Prescription Customization, Immediate Print, Patient File & Calendar Navigation (Completed & Verified)
- [x] **Doctor Signature & Per-Doctor A4 Template (`20261211223217_AddDoctorSignatureAndTemplate`)**:
  - Added `SignaturePath` (`nvarchar(500) NULL`) and `PrescriptionTemplatePath` (`nvarchar(500) NULL`) to `Doctor` (`Doctors` table).
  - Admin can upload, preview, replace, or remove Signature (PNG with transparency preferred) and A4 Prescription Template images on `Admin/Users/Edit` and `Admin/Users/Create` (`wwwroot/uploads/doctors/signatures` & `wwwroot/uploads/doctors/templates`).
- [x] **Conditional Diagnosis/Notes & Layered PDF Layout (`QuestPdfService` + `Doctor/Visit/Print`)**:
  - `QuestPdfService` (and printable `Print.cshtml`) layers fixed content on top of `Doctor.PrescriptionTemplatePath` via `page.Background()` when present, renders `Doctor.SignaturePath` directly above the doctor name (or omits cleanly if unset), and omits the entire Diagnosis / Notes block when empty (`Visit.Diagnosis`, `Visit.Notes`, `Prescription.Notes`).
- [x] **Immediate Print on `إنهاء الزيارة` & Persistent PDF Path on `Prescription.PdfBlobUrl`**:
  - `VisitController.FinishVisit` saves any active visit Diagnosis/Notes and unsaved medicines in one step, renders and saves the PDF to `wwwroot/uploads/prescriptions/rx-{id}.pdf`, stores the path on `Prescription.PdfBlobUrl`, sends the PDF inside any open WhatsApp session, redirects back to the viewed day on `/Doctor/Dashboard`, and triggers immediate browser `window.print()` via `#mcAutoPrintFrame` (`/Doctor/Visit/Print/{id}`).
  - Both Reception (`PatientDetails` + `DownloadPrescription`) and Doctor (`Patients` -> `PatientDetails` + `PrescriptionPdf`) list patient prescriptions with 12-hour Arabic timestamps and PDF download links.
- [x] **Day Navigation (Prev/Next + Calendar Picker) & Always-Filled Suggested `StartAt`**:
  - Both Doctor (`Index.cshtml` with Prev/Next Day buttons and interactive monthly Calendar Picker marking appointment days via `GetAppointmentDates`) and Reception (`Index.cshtml` with Prev/Next Day buttons + date selector + live SignalR KPI counter sync) preserve the selected day across all edits/saves/actions.
  - `AppointmentService.GetSuggestedStartDetailsAsync` and `QuickBook.cshtml` execute the suggested start lookup on initial load as well as Doctor/Date/Service changes, selecting the first available `WorkingHours` slot on empty days and showing a clear `#qbNoHoursAlert` warning when a day has no working hours or doctor time-off.

## Internal Staff Chat (Completed & Verified)
- [x] **Schema & Read State (`20261211224656_AddStaffChat`)**:
  - Added `ChatMessages` (`SenderUserId`, `Body` max 1000 chars, `SentAt`) and `ChatReadStates` (`UserId`, `LastReadMessageId`, `LastReadAt`) for persistent per-user unread counts across pages and reloads.
- [x] **Staff-Only Real-Time Chat (`ReceptionHub` + `StaffChatService` + `StaffChatController`)**:
  - Restricted strictly to authenticated `Admin`, `Doctor`, and `Reception` roles (`[Authorize]`, `JoinStaffChatGroup()`, `StaffMessageReceived`), trimming and validating message bodies (`1..1000` chars) via `SendChatMessageDtoValidator` and `StaffChatService`.
- [x] **Floating Bubble, Side Panel, Toast Alerts & Admin Read-Only Feed**:
  - `_StaffChatWidget.cshtml` renders on every dashboard screen (including Doctor Focus Mode where `data-focus-mode="true"` prevents stealing input focus), shows unread badges and Toastr excerpts when closed, marks messages read upon opening, and feeds Admin's read-only recent messages list on `Admin/Dashboard/Index.cshtml`.

## On-Demand Prescription PDF, Whole-Page Template Safe Area & Diagnosis Flow (Completed & Verified)
- [x] **No Disk PDF Writes (`20261212000748_UpdatePrescriptionPdfAndDoctorTemplate`)**:
  - Removed `Prescription.PdfBlobUrl` from Domain/EF Core (`DropColumn` in `20261212000748_UpdatePrescriptionPdfAndDoctorTemplate`), removed `wwwroot/uploads/prescriptions` disk writes, and removed `SavePrescriptionPdfFileAsync`.
  - `VisitController.PrescriptionPdf`, `VisitController.Print`, and `Reception/DashboardController.DownloadPrescription` generate and stream PDFs/print views on demand from DB entities.
  - `VisitController.FinishVisit` saves visit/prescription and redirects straight to `Doctor/Visit/Print/{id}` (auto-calling `window.print()`).
- [x] **Whole-Page Template Safe Area & Admin Overlay**:
  - Added `TemplateTopMm` (`40`), `TemplateBottomMm` (`35`), `TemplateSideMm` (`15`), and `TemplateHasSignature` (`false`) to `Doctor` with live safe-area dashed overlay preview on `Admin/Users/Edit.cshtml`.
  - When `Doctor.PrescriptionTemplatePath` is set, `QuestPdfService` and `Print.cshtml` omit the app header/footer, layer dynamic content strictly within `(topMm, bottomMm, sideMm)`, and render `SignaturePath` only when `!TemplateHasSignature`.
- [x] **Diagnosis End-to-End Persistence**:
  - `Visit/Index.cshtml` `#rxForm` (`SavePrescription`) and `#finishVisitForm` (`FinishVisit`) both carry `Diagnosis` and `VisitNotes` so typed diagnosis/notes are persisted on `Visit` before any reload or PDF/Print render, and verified across all 4 layout combinations (Template/No-Template × Diagnosis/No-Diagnosis).

## Appointment Lists & Pending Expiry (Completed & Verified)
- [x] **Admin Chat Card Removed**:
  - Removed the read-only recent staff messages card, ViewModel/data, and `IStaffChatService` query from `Admin/DashboardController.cs` and `Admin/Views/Dashboard/Index.cshtml`, while keeping the floating chat bubble and panel intact.
- [x] **Doctor Queue Strictly Active (`Confirmed`, `CheckedIn`, `InProgress`)**:
  - Excluded `Pending` (and `Completed`/`Cancelled`) appointments from `Doctor/Dashboard/Index` queue, KPI counters, order numbers, and `GetAppointmentDates` calendar markers; confirming a `Pending` appointment places it in the Doctor's queue at its scheduled time position.
- [x] **Reception Separate `بانتظار التأكيد` Section, Slot Holding & Expiry (`20261212001229_AddPendingExpiryMinutes`)**:
  - Split Reception's `GetReceptionTodayBoardAsync` into `PendingItems` (rendered in the dedicated **`بانتظار التأكيد`** section with `تأكيد الحجز` / `تأكيد العربون` / `إعفاء` / `إلغاء`) and `Items` (main queue).
  - Kept the filtered unique index `IX_Appointments_DoctorId_StartAt` (`[Status] <> 5`) covering both `Pending` and `Confirmed`, and added configurable `ClinicSettings.PendingExpiryMinutes` (default `60`) enforced both inline (`AppointmentService.ExpireStalePendingAsync`) and in the background (`PendingExpiryHostedService`).
