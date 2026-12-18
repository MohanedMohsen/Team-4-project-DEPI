# MediCare – Bugs, Security & Quality Audit

All findings below were verified directly from the source code during a read-only audit. **No code was modified.**

---

## 1. Security Findings

### [HIGH] SEC-01: Hardcoded WhatsApp Access Token in `appsettings.Development.json`
- **Location**: `MediCare.Web/appsettings.Development.json` (lines 8–14).
- **Evidence**: Contains plain-text `WhatsApp:AccessToken`, `PhoneNumberId`, `BusinessAccountId`, and `VerifyToken`.
- **Impact**: If committed to source control, anyone with repo access can impersonate the clinic's WhatsApp Business number. Should be moved to `dotnet user-secrets` or environment variables.

### [HIGH] SEC-02: Missing Meta Webhook Signature Verification
- **Location**: `MediCare.Web/Controllers/Api/WhatsAppWebhookController.cs` (`Receive` `[HttpPost]`).
- **Evidence**: `appsettings.json` defines `WhatsApp:AppSecret`, but `Receive` never validates the `X-Hub-Signature-256` header.
- **Impact**: Any external party can POST forged webhook payloads to `/api/whatsapp/webhook` to trigger bookings, cancel appointments, or verify phone numbers.

### [HIGH] SEC-03: Unrestricted File Upload Extensions on Doctor Visit Attachments & Voice Notes
- **Location**: `MediCare.Web/Areas/Doctor/Controllers/VisitController.cs` (`SaveVisit` lines 92–100, `UploadAttachment` lines 305–322) and `Areas/Admin/Controllers/SettingsController.cs` (`HeroDoctorImage`, `ClinicLogoImage`).
- **Evidence**: Unlike `UsersController.SaveDoctorAssetAsync` (which checks `AllowedImageExtensions`), `VisitController` and `SettingsController` save uploaded files directly under `wwwroot/uploads/` or `wwwroot/images/` without checking file extensions, MIME types, or file size limits.
- **Impact**: Authenticated users could upload `.html`, `.svg`, or `.js` files served statically by `UseStaticFiles()` (Stored XSS risk) or exhaust disk space.

### [MEDIUM] SEC-04: Missing Doctor Ownership Check (IDOR) in Doctor Area
- **Location**: `MediCare.Web/Areas/Doctor/Controllers/DashboardController.cs` (`AddWorkingHour`, `AddTimeOff`, `PatientDetails`, `StartVisit`) and `VisitController.cs` (`Index`, `SaveVisit`, `SavePrescription`, `FinishVisit`, `CancelVisit`, `UploadAttachment`, `Print`, `PrescriptionPdf`).
- **Evidence**: Actions accept `doctorId`, `appointmentId`, or `patientId` without verifying that a `Doctor`-role user owns that `DoctorId` (only `ResolveDoctorAsync` defaults to the current doctor when `doctorId` is null).
- **Impact**: In a multi-doctor clinic, one logged-in doctor can view or modify another doctor's schedule, appointments, or patient visits by changing query/form IDs.

### [MEDIUM] SEC-05: Unauthenticated SignalR Hub Group Joins
- **Location**: `MediCare.Web/Hubs/ReceptionHub.cs` (lines 9–13).
- **Evidence**: `JoinStaffChatGroup()` has `[Authorize]`, but `JoinReceptionGroup()` and `JoinDoctorGroup(int doctorId)` have no `[Authorize]` attribute.
- **Impact**: Any anonymous user can connect to `/hubs/reception` and subscribe to `QueueUpdated` notifications.

### [LOW] SEC-06: Missing Anti-Forgery Token on `QuickAddCustomDrug` & Anonymous Drug Read APIs
- **Location**: `MediCare.Web/Areas/Doctor/Controllers/VisitController.cs` (`QuickAddCustomDrug` line 338) and `MediCare.Web/Controllers/Api/DrugsApiController.cs`.
- **Evidence**: `QuickAddCustomDrug` is a `[HttpPost]` without `[ValidateAntiForgeryToken]`, and `DrugsApiController` `GET` endpoints (`brands`, `forms`, `options`) are anonymous.

---

## 2. Bugs & Incomplete Features

### [HIGH] BUG-01: Changing User Role in `Admin/Users/Edit` Does Not Create `Doctor` or `Receptionist` Profile
- **Location**: `MediCare.Web/Areas/Admin/Controllers/UsersController.cs` (lines 163–205).
- **Evidence**: If an Admin edits a `Reception` user and changes their role to `Doctor`, `UsersController.Edit` updates `AspNetUserRoles` and queries `Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id)` — which is `null`, so no `Doctor` row is created.
- **Impact**: Logging in as that user redirects to `/Doctor/Dashboard`, which fails with `"لا يوجد ملف طبيب مرتبط بهذا الحساب."`.

### [MEDIUM] BUG-02: `ServicesController.Edit` Has No UI Trigger
- **Location**: `MediCare.Web/Areas/Admin/Controllers/ServicesController.cs` (line 48) vs `Areas/Admin/Views/Services/Index.cshtml`.
- **Evidence**: `ServicesController` implements `[HttpPost] Edit(ServiceVm model)`, but `Services/Index.cshtml` only renders `Create` and `ToggleActive` forms.
- **Impact**: Administrators cannot edit an existing service's name, duration, or price from the UI.

### [MEDIUM] BUG-03: Forgot Password Non-Functional Without `SendGrid:ApiKey`
- **Location**: `MediCare.Infrastructure/Services/SendGridEmailService.cs` (lines 28–32).
- **Evidence**: When `SendGrid:ApiKey` is empty (default), `SendAsync` logs `"SendGrid ApiKey not configured. Mock email..."` without sending an email or logging the reset URL, and Admin has no password reset button in `Admin/Users`.
- **Impact**: Staff cannot recover forgotten passwords in default local/dev deployments.

### [MEDIUM] BUG-04: `EditUserVm` Lacks Validation & `ModelState.IsValid` Check
- **Location**: `MediCare.Web/Areas/Admin/Controllers/UsersController.cs` (`Edit` POST, lines 153–161).
- **Evidence**: No FluentValidation validator exists for `EditUserVm`, and `UsersController.Edit` never checks `ModelState.IsValid` before calling `model.FullName.Trim()`.

### [LOW] BUG-05: `HomeController.Index` / `PublicClinicController.Index` Crash if `ClinicSettings` Empty
- **Location**: `MediCare.Web/Controllers/HomeController.cs` (line 21), `PublicClinicController.cs` (lines 34, 56, 78, 126).
- **Evidence**: Uses `.FirstAsync()` without null fallback (safe only as long as `IdentitySeeder` has seeded a row).

### [LOW] BUG-06: Partial English Localization Coverage
- **Location**: `MediCare.Web/wwwroot/js/medicare-i18n.js` & Razor `.cshtml` views.
- **Evidence**: Only elements tagged with `data-i18n` are translated when switching to English; many dashboard headings, labels, and server-rendered validation/toast messages remain in Arabic.

### [LOW] BUG-07: `Reception/DashboardController.Index` & `Admin/AuditLogs` Limitations
- **Evidence**: `AuditLogs/Index.cshtml` does not render `OldJson`/`NewJson`; `AppointmentService.RescheduleAsync` is implemented in Application layer but has no controller action or UI; `Doctor/Schedule` allows adding shifts/time-off but not deleting them.

---

## 3. Build & Environment Note
- During the audit, `dotnet --version` returned `10.0.401`. Running `dotnet build --no-restore` in the sandboxed environment compiled `MediCare.Domain` and exited with code `1` (`0 Warning(s), 0 Error(s)`) after ~2 minutes without printing a compiler error.
