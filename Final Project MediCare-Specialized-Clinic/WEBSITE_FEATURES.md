# MediCare — Website Features Documentation

This document provides a complete, codebase-verified reference of all features, user roles, routes, forms, APIs, real-time hubs, and business rules implemented in the **MediCare** clinic management web application.

---

## 1. Website Overview

### Project Purpose
**MediCare** is a full-stack Arabic RTL (Right-to-Left) medical clinic management and online booking platform built on **.NET 8 (ASP.NET Core MVC)** with Entity Framework Core, SQL Server, ASP.NET Core Identity, SignalR, FluentValidation, QuestPDF, and QRCoder. It enables patients to book appointments online or via WhatsApp without creating an account, while empowering clinic staff (Administrators, Receptionists, and Doctors) to manage scheduling, queues, billing/deposits, medical visits, and electronic prescriptions in real time.

### Architecture Layers
- **`MediCare.Domain`**: Core entities, enums, domain constants (`AppRoles`), and repository/service interfaces.
- **`MediCare.Application`**: Business services (`AppointmentService`, `BillingService`, `VisitService`, `BotFlowEngine`, `StaffChatService`, `AuditService`), appointment state machine (`AppointmentStateMachine`), DTOs, FluentValidation validators, `PhoneNormalizer`, and `ArabicTimeFormatter`.
- **`MediCare.Infrastructure`**: EF Core `ApplicationDbContext`, entity configurations, migrations, `IdentitySeeder`, `QuestPdfService`, `WhatsAppCloudService` / `MockWhatsAppService`, `SendGridEmailService`, and `PendingExpiryHostedService`.
- **`MediCare.Web`**: ASP.NET Core MVC application organized into public controllers, API controllers, SignalR hub (`ReceptionHub`), ViewComponents (`ClinicBrand`), TagHelpers (`StatusBadgeTagHelper`), and role-scoped Areas (`Admin`, `Doctor`, `Reception`).

### User Roles (`AppRoles`)
| Role | Constant | Description |
|---|---|---|
| **Administrator** | `Admin` | Full clinic configuration, user/doctor/service management, schedules & vacations, audit logs, plus access to Doctor and Reception areas. |
| **Doctor** | `Doctor` | Manages daily patient queue, conducts consultations in Focus Mode, writes visit notes/diagnoses, uploads attachments, builds/prints/sends prescriptions, and manages personal working hours & time-off. |
| **Reception** | `Reception` | Manages the daily appointment board, confirms pending/deposit bookings, checks in patients, performs walk-in/quick bookings with vitals & billing, collects payments, and manages patient records. |
| **Public Patients** | *(Unauthenticated)* | Patients do not have login accounts; they browse doctors/services and book via the public web portal or WhatsApp bot, identified by `(FullName, Phone)`. |

---

## 2. Authentication & Authorization

### Features & Flows
1. **Staff Login (`/Account/Login`)**
   - **Purpose**: Authenticates staff users (`Admin`, `Doctor`, `Reception`).
   - **Behavior**: Validates email and password via `LoginViewModelValidator` and `SignInManager.PasswordSignInAsync` with `lockoutOnFailure: true`. Checks `user.IsActive`; inactive accounts are rejected.
   - **Cookie Policy**: Cookie expiration is `12 hours`; unauthenticated requests redirect to `/Account/Login` and unauthorized role requests redirect to `/Account/AccessDenied`.
   - **Post-Login Redirect**: Redirects to local `ReturnUrl` if present, otherwise routes by role (`Admin` -> `/Admin/Dashboard`, `Doctor` -> `/Doctor/Dashboard`, `Reception` -> `/Reception/Dashboard`).
   - **Authenticated Guard**: Visiting `/Account/Login` while already signed in redirects directly to the user's role dashboard.
2. **Logout (`/Account/Logout`)**
   - **Behavior**: `POST` with anti-forgery token signs the user out via `SignInManager.SignOutAsync()` and redirects to `/`.
3. **Forgot Password & Reset Password (`/Account/ForgotPassword`, `/Account/ResetPassword`)**
   - **Behavior**: Generates a password reset token via `UserManager.GeneratePasswordResetTokenAsync` and sends an HTML reset link email via `IEmailSender` (`SendGridEmailService`, which logs a mock email if `SendGrid:ApiKey` is empty). Shows a generic confirmation message regardless of whether the email exists. `ResetPassword` validates `NewPassword` (min 8 chars) and `ConfirmPassword` match before calling `UserManager.ResetPasswordAsync`.
4. **Account Lockout & Access Denied (`/Account/Lockout`, `/Account/AccessDenied`)**
   - **Behavior**: Displays informative status screens when repeated failed login attempts trigger Identity lockout (15-minute cooldown message) or when an authenticated user accesses an area outside their role.
5. **User Profile (`/Account/Profile`) — `[Authorize]`**
   - **Purpose**: Allows any authenticated staff member to update their own `FullName`, `PhoneNumber` (normalized to Egyptian `+20` format), and `PreferredLanguage` (`ar` or `en`), and optionally change their password by providing both `CurrentPassword` and `NewPassword`. `Email` is read-only.

---

## 3. Public Clinic Portal & Online Booking

### 3.1 Clinic Landing Page (`/` and `/clinic/{slug?}`)
- **Controller**: `HomeController.Index`, `PublicClinicController.Index`
- **Access**: Public (anonymous)
- **What It Displays**:
  - Clinic branding (`ClinicSettings.ClinicName`, `ClinicSettings.Address`, `ClinicBrand` ViewComponent displaying `/images/clinic-logo.png` if uploaded or `/images/clinic-logo.svg` fallback, and `/images/hero-doctor.png`).
  - Clinic activity metrics: completed visits baseline count (`Math.Max(1240, completedCount + 1240)`), average consultation duration (`AvgWaitMinutes`), and count of public doctors.
  - Public Doctors list (`Doctor.IsPublic == true`): Doctor name, specialty, bio, slot duration, and direct **"احجز مع الطبيب"** link (`/book?doctorId=...`).
  - Active Services & Pricing list (`Service.IsActive == true`): Service name, duration (minutes), price (`ج.م`), and direct **"احجز هذه الخدمة"** link (`/book?serviceId=...`).

### 3.2 Online Appointment Booking (`/book` and `/clinic/{slug}/book`)
- **Controller**: `PublicClinicController.Book` (`GET` & `POST`)
- **Access**: Public (anonymous)
- **How It Works**:
  1. Patient enters `PatientName` (required, max 200) and Egyptian mobile `Phone` (required, validated via `PhoneNormalizer.IsValidEgyptian`).
  2. Patient selects `DoctorId`, `ServiceId`, and date (`#pubDate`, min = today).
  3. Frontend fetches `/api/slots?doctorId={docId}&date={date}&serviceId={srvId}` and renders clickable slot buttons (formatted in 12-hour Arabic `ص`/`م`; past or overlapping slots are disabled). Selecting a slot sets hidden `#pubStartAt`.
  4. If `ClinicSettings.DepositEnabled == true`, a `DepositMethod` dropdown is shown (`InstaPay`, `VodafoneCash`, `BankTransfer`, `Cash`).
  5. Submitting creates an appointment with `BookingSource.Web`, `ForcePendingWebsiteVerification = true`, status `Pending`, and a generated `MC-XXXXXX` verification code (`AppointmentService.BookAsync`).
- **Business Rules**:
  - Enforces a maximum of **2 active future appointments** (`StartAt >= DateTime.Now` and status neither `Cancelled` nor `Completed`) per patient phone number for non-Reception bookings.
  - Prevents booking on doctor `TimeOff` dates or overlapping with non-cancelled appointments.

### 3.3 Booking Confirmation & WhatsApp Verification (`/booking/confirmation/{id}`)
- **Controller**: `PublicClinicController.BookingConfirmation`
- **Access**: Public (anonymous)
- **What It Does**:
  - Displays the generated `MC-XXXXXX` verification code and a pre-filled `https://wa.me/{clinicPhone}?text=تأكيد حجز {VerificationCode}` button so the patient can confirm their phone and booking via WhatsApp.
  - Displays patient name, doctor, service, 12-hour formatted date/time, and `<status-badge>` for appointment status.
  - If `DepositStatus == DepositStatus.Pending`, displays the required deposit amount and payment instructions for the chosen `DepositMethod`.

---

## 4. WhatsApp Cloud Integration & Bot Flow Engine

- **Endpoint**: `/api/whatsapp/webhook` (`WhatsAppWebhookController`, `[AllowAnonymous]`)
- **Verification (`GET`)**: Validates `hub.mode == "subscribe"` and `hub.verify_token` against `WhatsApp:VerifyToken`, returning `hub.challenge`.
- **Webhook Processing (`POST`)**:
  - Processes delivery status updates (`delivered`, `read`, `failed`, `sent`) on `WhatsAppMessages`.
  - Extracts inbound text, interactive replies (`button_reply` / `list_reply`), or audio media IDs and routes them to `BotFlowEngine.HandleAsync`.
- **24-Hour Free Session Window**:
  - `WhatsAppConversation` tracks `LastInboundAt` and `WindowExpiresAt = LastInboundAt + 24h`. Both `WhatsAppCloudService` and `MockWhatsAppService` only send replies or prescription PDFs inside an open 24-hour inbound session (`IsWindowOpen()`).
- **Supported Bot Flows (`BotFlowEngine`)**:
  1. **Verification Code Confirmation**: Any message matching `MC-\d{6}` calls `ConfirmByVerificationCodeAsync`, marks `IsPhoneVerified = true` across all `Patient` rows sharing that phone, transitions `Pending` -> `Confirmed` (unless deposit is still `Pending`), and replies with booking details or deposit instructions.
  2. **Main Menu (`Idle`)**: Sends an interactive list with 4 options: `new_booking` ("حجز جديد"), `my_appointment` ("موعدي"), `cancel_booking` ("إلغاء موعد"), `talk_reception` ("التحدث مع الاستقبال").
  3. **Multi-Step Booking (`Booking`)**: Guides the user sequentially through `service` -> `day` (next 7 available days) -> `slot` (up to 10 available slots formatted in Arabic 12h time) -> `name` (full patient name, 2–200 chars; typing `"إلغاء"`/`"cancel"` aborts) -> `confirm` (`"تأكيد"` / `"confirm"` / `"1"` creates the appointment with `BookingSource.WhatsApp` and marks the phone verified).
  4. **My Appointment (`my_appointment`)**: Lists all upcoming non-cancelled/non-completed appointments for the sender's phone, including live queue position (`GetQueuePositionAsync`).
  5. **Cancel Booking (`cancel_booking`)**: Cancels the earliest upcoming non-cancelled/non-completed appointment for that phone with reason `"إلغاء من المريض عبر واتساب"`.
  6. **Talk to Reception (`talk_reception`)**: Sets conversation state to `TalkingToReception` and notifies the patient that reception will reply during working hours.

---

## 5. Reception Dashboard & Workflows (`/Reception/Dashboard`)

**Access**: `Reception` and `Admin` roles (`[Authorize(Roles = "Reception,Admin")]`).

### 5.1 Daily Reception Board (`/Reception/Dashboard/Index`)
- **Date & Doctor Filtering**: Navigate with **اليوم السابق** / **اليوم التالي**, date picker, **اليوم** shortcut, and **كل الأطباء** doctor dropdown.
- **Live KPI Counters** (auto-updated via SignalR `QueueUpdated` -> `GetDayCounters`):
  - `حجوزات اليوم المختار`: Count of non-cancelled, non-pending appointments on the selected date.
  - `وصلوا العيادة (Checked-in)`: Count of `CheckedIn` or `InProgress` appointments.
  - `المتبقيين`: Count of `Confirmed` or `CheckedIn` appointments.
  - `المحصل في اليوم المختار`: Sum of `Invoice.Paid` where `PaidAt` falls on the selected date.
- **Collapsible Payment Instructions**: Displays `Cash`, `VodafoneCash`, `InstaPay`, and `BankTransfer` instructions from `ClinicSettings`.
- **Main Appointments Queue (`_TodayBoardRows`)**:
  - Displays time, patient name + phone verification icon + phone, doctor, service, appointment `<status-badge>`, queue number (`#QueuePosition`), deposit/invoice badges, paid/total amount, payment timestamp, remaining balance, and invoice note.
  - **Available Row Actions**:
    - **وصول (`CheckIn`)**: Available when `Status == Confirmed`; sets `CheckedInAt`, computes queue position, and notifies Doctor/Reception via SignalR.
    - **تحصيل المتبقي (`openRecordPaymentModal`)**: Available when `InvoiceRemaining > 0` and not `Cancelled`; opens `#recordPaymentModal` pre-selected for that appointment.
    - **تأكيد العربون (`ConfirmDeposit`)**: Available when `DepositStatus == Pending`; marks deposit paid, applies deposit amount to the invoice, and confirms the appointment if `Pending`.
    - **إعفاء (`WaiveDeposit`)**: Waives the deposit (`DepositStatus.Waived`, `DepositAmount = 0`, records `WaivedByUserId`) and confirms if `Pending`.
    - **إلغاء (`CancelAppointment`)**: Available for `Pending`, `Confirmed`, or `CheckedIn` with SweetAlert2 confirmation (`mcConfirmSubmit`).
- **Pending Confirmation Section (`بانتظار التأكيد` / `_PendingBoardRows`)**:
  - Lists `AppointmentStatus.Pending` bookings separately with actions to **تأكيد العربون** + **إعفاء** (if deposit pending), **تأكيد الحجز** (`ConfirmAppointment`), or **إلغاء**.
- **Record Payment Modal (`#recordPaymentModal`)**:
  - Allows selecting any non-cancelled appointment with `InvoiceRemaining > 0`, entering `amount` (pre-filled with remaining balance), choosing `PaymentMethod` (`Cash`, `VodafoneCash`, `InstaPay`, `BankTransfer`), and adding an optional `note` (max 500 chars). Calls `BillingService.RecordPaymentAsync` and logs to `AuditLogs`.

### 5.2 Quick Book / Walk-in (`/Reception/Dashboard/QuickBook`)
- **Purpose**: Single-screen booking, patient registration/lookup, optional vitals entry, immediate payment collection, and optional immediate check-in.
- **Interactive Features**:
  - **Auto-Suggested Time (`/Reception/Dashboard/GetSuggestedStart`)**: Automatically calculates the next free slot (`LastStartAt + Duration` or first available `WorkingHour` slot) whenever Doctor, Service, or Date changes; shows `#qbNoHoursAlert` if the doctor has no working hours or is on `TimeOff`. The `StartAt` datetime input remains manually editable.
  - **Available Slots Chips (`/Reception/Dashboard/GetSlots`)**: Displays available slots for quick one-click selection.
  - **Patient Search & Phone Lookup**:
    - `#qbPatientSearch` queries `/Reception/Dashboard/SearchPatients?term=...` (min 2 chars) by name or phone to auto-fill existing patient data.
    - `#qbPhone` blur queries `/Reception/Dashboard/LookupPatientByPhone?phone=...`; if multiple family members share the phone, renders chip buttons to pick one or lets reception enter a new name to create a separate `Patient` row.
  - **Optional Demographics & Vitals**: `Age` (0–120), `Gender` (`Male`/`Female`), `ChronicConditions` (max 500), `BloodPressureSystolic` (40–300), `BloodPressureDiastolic` (20–200), `BloodSugar` (20–1000 mg/dL), `TemperatureC` (30–45 °C).
  - **Atomic Billing & Invoice**: `Amount` auto-fills from the selected `Service.Price`. Supports full or partial payment (`Amount <= Service.Price`; if `Service.Price > 0`, `Amount` must be `> 0`), `Method`, and optional `Note`. Executed inside a database transaction (`BookAsync`).
  - **Immediate Check-in**: Checked by default (`ImmediateCheckIn = true`), calling `CheckInAsync` immediately after booking.

### 5.3 Patient Directory & Patient File (`/Reception/Dashboard/Patients`, `/Reception/Dashboard/PatientDetails/{id}`)
- **Patient Directory (`Patients`)**: Search by full name or phone (up to 100 matching records) with phone-verified badges.
- **Patient File (`PatientDetails`)**:
  - Edit & save patient demographics (`UpdatePatient`): `FullName`, `Phone` (re-normalized and synced for `IsPhoneVerified`), `Age`, `Gender`, `BloodType`, `ChronicConditions`.
  - View appointment history, invoices (`Total`, `Paid`, `Remaining`, `IssuedAt`, `PaidAt`, `InvoiceStatus`), and issued prescriptions with **تحميل PDF** (`/Reception/Dashboard/DownloadPrescription/{id}`).

---

## 6. Doctor Dashboard & Consultation Workspace

**Access**: `Doctor` and `Admin` roles (`[Authorize(Roles = "Doctor,Admin")]`). If an `Admin` accesses without `doctorId`, `ResolveDoctorAsync` falls back to the first registered doctor.

### 6.1 Doctor Daily Queue (`/Doctor/Dashboard/Index`)
- **KPI Cards**:
  - `بانتظار الدخول (Checked-in)`
  - `تم الكشف` (`CompletedCount`)
  - `إجمالي مواعيد اليوم المختار`
- **Navigation & Interactive Monthly Calendar**:
  - Prev/Next day links, Today shortcut, patient name/phone search form, and a custom monthly calendar popover (`#docCalendarToggle`) powered by `/Doctor/Dashboard/GetAppointmentDates?doctorId=...&year=...&month=...` highlighting dates that have scheduled appointments.
- **Active Queue Table**:
  - Lists `Confirmed`, `CheckedIn`, and `InProgress` appointments ordered by `CheckedInAt ?? StartAt`, then `StartAt`, then `Id` (excludes `Pending`, `Completed`, `Cancelled`).
  - **بدء الكشف (`StartVisit`)**: `POST` action that transitions the appointment (`Pending`->`Confirmed`->`CheckedIn`->`InProgress`) and opens `/Doctor/Visit?appointmentId=...`. Includes an `isStartingVisit` JS guard so SignalR `QueueUpdated` reloads do not interrupt navigation.
- **Completed Consultations Table**: Lists `Completed` appointments for the selected day.

### 6.2 Doctor Consultation Workspace (`/Doctor/Visit/Index?appointmentId={id}`)
- **Focus Mode**:
  - When `Appointment.Status == InProgress`, `ViewData["HideNavigation"] = true` hides the sidebar and topbar (`mc-focus-mode`), and a `beforeunload` browser prompt warns against accidental tab close or refresh until the doctor submits a visit action or finishes/cancels the visit.
  - Note: Staff chat widget (`_StaffChatWidget`) remains available with `data-focus-mode="true"` (does not steal input focus on open).
- **Top Header Bar**: Shows patient name, phone, appointment time, service name, status badge, **إنهاء الزيارة** (`FinishVisit`), and **إلغاء الزيارة** (`CancelVisit` with SweetAlert2 confirmation). When the visit is already `Completed` or `Cancelled`, shows **رجوع للقائمة**.
- **Left Column (Patient Context)**:
  - **Patient Summary & Vitals**: Age, gender, chronic conditions, allergies (if set), and per-visit vitals recorded at reception (BP, blood sugar, temperature — omitted if none recorded).
  - **Visit Attachments (`UploadAttachment`)**: Upload files categorized as `Lab` (تحليل), `Xray` (أشعة), or `Report` (تقرير) to `/uploads/attachments/` and view existing attachments.
  - **Medical Timeline (`#timelineAcc`)**: Collapsible history of the patient's previous visits (date, doctor, diagnosis, notes, and direct links to previous prescription PDFs).
- **Right Column (Clinical Documentation & Prescription)**:
  - **Visit Details (`SaveVisit`)**: Optional `Diagnosis`, `Notes`, and optional audio `voiceNoteFile` upload (saved to `/uploads/voicenotes/` with inline `<audio controls>` playback).
  - **Prescription Builder**:
    - 3-step drug lookup via `/Doctor/Visit/SearchBrands` (min 2 chars, ordered by `UsageCount`), `/Doctor/Visit/GetDosageForms`, and `/Doctor/Visit/GetDrugs` (includes doctor-specific custom drugs).
    - **Quick-Add Custom Drug Modal (`#customDrugModal`)**: Creates a custom drug/brand via `POST /Doctor/Visit/QuickAddCustomDrug` and immediately selects it.
    - **Dosage Helpers**: Quick-fill chips for Dose (`قرص واحد`, `5 مل`), Frequency (`مرة يومياً`, `مرتين يومياً`, `3 مرات يومياً`), Duration in days (default `5`), and Instructions (`بعد الأكل`, `قبل الأكل`).
    - **Rx Items Table**: Add/remove drugs dynamically before submitting `SavePrescription` (which also carries `Diagnosis` and `VisitNotes` from the visit form so unsaved text is persisted).
  - **Issued Prescriptions List**: Lists prescriptions created during this visit with **طباعة** (`Print`) and **تحميل PDF** (`PrescriptionPdf`) actions.
- **Finish Visit (`FinishVisit`)**:
  - Saves any typed `Diagnosis` / `Notes` and unsaved `rxItems` in one step, transitions the appointment to `Completed` (`CompleteVisitAsync`), renders the latest prescription PDF via `QuestPdfService`, attempts to send the PDF over WhatsApp if a 24h session is open (`SendDocumentAsync`), logs `FinishVisit` to `AuditLogs`, and redirects to `/Doctor/Visit/Print/{rxId}` (or back to `/Doctor/Dashboard` if no prescription was issued).

### 6.3 Printable Prescription & PDF (`/Doctor/Visit/Print/{id}`, `/Doctor/Visit/PrescriptionPdf/{id}`)
- **Print View (`Print.cshtml`)**: Standalone A4 view (`210mm × 297mm`) with a `.no-print` toolbar (**طباعة الآن**, **تحميل PDF**, **العودة لقائمة اليوم**) and auto-triggers `window.print()` on load.
- **PDF Generation (`QuestPdfService`)**: Generates A4 RTL Arabic PDFs on demand (no disk writes) with QR verification payload (`MEDICARE-RX-{Id}-P{PatientId}-D{DoctorId}-{IssuedAt:yyyyMMdd}`).
- **Per-Doctor Template Support**:
  - When `Doctor.PrescriptionTemplatePath` is set, the clinic header/footer are omitted and content is layered over the A4 background image within `TemplateTopMm`, `TemplateBottomMm`, and `TemplateSideMm`.
  - `Doctor.SignaturePath` is rendered unless `TemplateHasSignature == true`.
  - Diagnosis and notes boxes are omitted automatically when blank.

### 6.4 Doctor Schedule & Patients (`/Doctor/Dashboard/Schedule`, `Patients`, `PatientDetails`)
- **Schedule (`Schedule`)**: Allows the doctor to view and add weekly `WorkingHours` (with overlap validation) and `TimeOff` vacations.
- **My Patients (`Patients`, `PatientDetails`)**: Lists distinct patients who have appointments with the doctor (searchable by name/phone, displaying allergies and chronic conditions) and links to a read-only patient file showing prescriptions (with PDF download) and past appointments.

---

## 7. Administration Module (`/Admin/*`)

**Access**: `Admin` role only (`[Authorize(Roles = "Admin")]`).

1. **Admin Dashboard (`/Admin/Dashboard`)**:
   - Displays KPIs for total registered doctors (`DoctorsCount`), active services (`ServicesCount`), and today's appointments (`TodayBookingsCount`), plus quick navigation cards to Settings, Services, Users, and Schedules.
2. **Clinic Settings & Deposit Policy (`/Admin/Settings`)**:
   - Configures `ClinicName`, `Phone`, `Address`, `CancelWindowHours` (0–168h), `PendingExpiryMinutes` (5–1440 min, default 60), `PublicSlug`, `WhatsAppPhoneNumberId`, `DepositEnabled` switch, `DepositPercent` (0–100%), payment instructions (`Cash`, `VodafoneCash`, `InstaPay`, `BankTransfer`), `SeoTitle`, and file uploads for `/images/hero-doctor.png` and `/images/clinic-logo.png`. Logs `UpdateClinicSettings` to `AuditLogs`.
3. **Services & Pricing (`/Admin/Services`)**:
   - Lists all clinic services, adds new active services (`Name`, `Duration`, `Price`), and toggles `IsActive` (`ToggleActive`). (Controller also exposes `Edit` POST endpoint.)
4. **User & Doctor Template Management (`/Admin/Users`)**:
   - **Index**: Lists all system users with role badge, active/disabled status, Edit link, and `ToggleActive` button.
   - **Create (`/Admin/Users/Create`)**: Creates an `ApplicationUser` with normalized Egyptian phone and assigns `Admin`, `Doctor`, or `Reception`. When `Doctor` is selected, shows fields for `Specialty`, `SlotMinutes`, `SignatureImage`, and `PrescriptionTemplateImage` (saved under `wwwroot/uploads/doctors/signatures` and `templates`). When `Reception` is selected, creates a `Receptionist` profile.
   - **Edit (`/Admin/Users/Edit/{id}`)**: Edits name, phone, role, active state, and (for doctors) specialty, signature upload/removal, A4 prescription template upload/removal, safe-area margins (`TemplateTopMm`, `TemplateBottomMm`, `TemplateSideMm`), and `TemplateHasSignature` with a **live dashed A4 safe-area preview**. Logs `CreateUser` and `EditUser` to `AuditLogs`.
5. **Schedules & Vacations (`/Admin/Schedules/WorkingHours`, `/Admin/Schedules/Vacations`)**:
   - **WorkingHours**: Filter by doctor, add weekly shifts (`DayOfWeek`, `StartTime`, `EndTime`, optional `BreakStart`/`BreakEnd`) with overlap validation, and delete shifts.
   - **Vacations (`TimeOff`)**: Register doctor leave (`FromDate`, `ToDate`, `Reason`) and delete leave entries. Before saving, checks for non-cancelled appointments in the date range; if conflicts exist, displays a warning listing affected patients and requires confirmation (`ForceCreate = true`) to proceed.
6. **Audit Logs (`/Admin/AuditLogs`)**:
   - Displays the latest 150 `AuditLog` records (`At`, `User.FullName`, `Action`, `Entity`, `EntityId`) with optional filtering by `entity` name.

---

## 8. Internal Staff Real-Time Chat

- **Partial**: `Views/Shared/_StaffChatWidget.cshtml` (rendered on `_DashboardLayout`, including Doctor Focus Mode).
- **Access**: Authenticated `Admin`, `Doctor`, and `Reception` roles (`StaffChatController`, `ReceptionHub.JoinStaffChatGroup`).
- **How It Works**:
  - Floating chat button (`#mcStaffChatBubble`) with unread count badge (`#mcStaffChatBadge`) toggles a slide-out drawer (`#mcStaffChatPanel`).
  - Loads up to 80 recent messages and unread state on page load via `GET /StaffChat/State`.
  - Sending a message (`POST /StaffChat/Send` with anti-forgery token, 1–1000 chars validated by `SendChatMessageDtoValidator`) persists `ChatMessage`, updates sender's `ChatReadState`, and broadcasts `StaffMessageReceived` over SignalR `/hubs/reception`.
  - When the drawer is closed, incoming messages from other staff increment the unread badge and trigger a clickable Toastr alert preview (70-char excerpt). Opening the drawer marks messages read via `POST /StaffChat/MarkRead`.

---

## 9. API Endpoints & SignalR Hub Reference

| Endpoint / Route | Method | Auth | Purpose |
|---|---|---|---|
| `/api/slots` | `GET` | Anonymous | Returns available/unavailable time slots (`startAt`, `endAt`, `label`, `isAvailable`) for `doctorId`, `date`, `serviceId`. |
| `/api/drugs/brands` | `GET` | Anonymous | Searches `DrugBrands` by English/Arabic name or active ingredient (`term`, `take` 1–50). |
| `/api/drugs/forms` | `GET` | Anonymous | Lists distinct `DosageForms` available for `brandId`. |
| `/api/drugs/options` | `GET` | Anonymous | Lists `Drugs` for `brandId` + `dosageFormId`, filtered by `doctorId` for custom drugs. |
| `/api/drugs/custom` | `POST` | `Doctor, Admin` | Quick-adds a custom `Drug` (and `DrugBrand` if missing). |
| `/api/whatsapp/webhook` | `GET` | Anonymous | Meta WhatsApp webhook challenge verification. |
| `/api/whatsapp/webhook` | `POST` | Anonymous | Processes inbound WhatsApp messages and delivery statuses. |
| `/StaffChat/State` | `GET` | `Admin, Doctor, Reception` | Returns recent messages, `currentUserId`, `latestMessageId`, and `unreadCount`. |
| `/StaffChat/Send` | `POST` | `Admin, Doctor, Reception` | Sends a staff chat message (anti-forgery required). |
| `/StaffChat/MarkRead` | `POST` | `Admin, Doctor, Reception` | Updates `ChatReadState` for the current user (anti-forgery required). |
| `/hubs/reception` | SignalR | Mixed | Groups: `Reception` (`QueueUpdated`), `Doctor_{doctorId}` (`QueueUpdated`), `StaffChat` (`StaffMessageReceived`, `[Authorize]` on `JoinStaffChatGroup`). |

---

## 10. Core Business Rules & Automation

1. **Appointment State Machine (`AppointmentStateMachine`)**:
   - `Pending` -> `Confirmed`, `Cancelled`
   - `Confirmed` -> `Confirmed`, `CheckedIn`, `Cancelled`
   - `CheckedIn` -> `InProgress`, `Cancelled`
   - `InProgress` -> `Completed`, `Cancelled`
   - `Completed` and `Cancelled` are terminal states.
   - `ConfirmedAt` and `CheckedInAt` are timestamped automatically on first transition to those states.
2. **Automatic Pending Booking Expiry**:
   - `PendingExpiryHostedService` runs every `1 minute` (and `ExpireStalePendingAsync` also runs inline before slot queries, board loads, verification, and booking) to cancel `Pending` appointments older than `ClinicSettings.PendingExpiryMinutes` (default `60` minutes) with reason `"انتهت مهلة تأكيد الحجز المعلق تلقائياً"` and broadcasts `QueueUpdated`.
3. **Slot Holding & Conflict Prevention**:
   - Non-cancelled appointments (including `Pending` and `Confirmed`) block overlapping time slots for the same doctor.
   - Doctors cannot be booked on `TimeOff` dates or into `WorkingHour` break windows.
4. **Patient Identity & Phone Verification**:
   - `PhoneNormalizer.NormalizeEgyptian` standardizes Egyptian mobile numbers (`010/011/012/015...`) to `+201XXXXXXXXX` (`^\+201[0125][0-9]{8}$`).
   - `ResolvePatientAsync` matches existing patients by normalized `Phone` **and** case-insensitive trimmed `FullName`, allowing multiple individuals (e.g., family members) to share one phone number as distinct `Patient` records.
   - `IsPhoneVerified` is synchronized across all `Patient` records sharing the same phone whenever verified via WhatsApp booking, verification code (`MC-XXXXXX`), or patient update.
5. **12-Hour Arabic Time Formatting**:
   - `ArabicTimeFormatter` and `@Html.FormatTime12(...)` / `@Html.FormatDateTime12(...)` format UI timestamps consistently in 12-hour Arabic (`ص` / `م`) while preserving ISO/24h formats in DB storage and `/api/slots`.
6. **Seeded Default Accounts (`IdentitySeeder`)**:
   - Admin: `admin@medicare.local` (`Admin@123456`)
   - Doctor: `doctor@medicare.local` (`Doctor@123456`)
   - Reception: `reception@medicare.local` (`Reception@123`)
