# MediCare – Complete Website Feature Inventory

This document catalogs every feature inspected in the MediCare codebase, distinguishing between **Fully Implemented**, **Partially Implemented**, **UI-Only / Incomplete**, and **Missing** features.

---

## Status Legend
- **Fully Implemented**: End-to-end backend + frontend + persistence verified in source code.
- **Partially Implemented**: Core backend or UI exists, but a key part (e.g., UI trigger, validation, or delivery) is missing.
- **Not Implemented**: Absent from the codebase.

---

## 1. Public Website Features

| # | Feature | Status | Location | Roles |
|---|---|---|---|---|
| 1.1 | Clinic Landing Page | Fully Implemented | `HomeController.Index`, `PublicClinicController.Index`, `Views/PublicClinic/Index.cshtml` | Anonymous / All |
| 1.2 | Public Online Booking | Fully Implemented | `PublicClinicController.Book`, `Views/PublicClinic/Book.cshtml`, `SlotsApiController` | Anonymous / All |
| 1.3 | Booking Confirmation & WhatsApp Verification Link | Fully Implemented | `PublicClinicController.BookingConfirmation`, `Views/PublicClinic/BookingConfirmation.cshtml` | Anonymous / All |
| 1.4 | Privacy Policy Page | Fully Implemented | `Views/Home/Privacy.cshtml` | Anonymous / All |
| 1.5 | Light / Dark Theme Switcher | Fully Implemented | `wwwroot/js/medicare-i18n.js`, `wwwroot/css/medicare-theme.css` | All |
| 1.6 | Arabic / English Language Switcher | Partially Implemented | `wwwroot/js/medicare-i18n.js` | All |

### Detailed Breakdown (Public)
- **1.1 Clinic Landing Page (`/`, `/clinic/{slug?}`)**:
  - **What it does**: Displays clinic branding (`ClinicBrandViewComponent`), completed visits counter (`Math.Max(1240, completedCount + 1240)`), average wait time, public doctors (`Doctor.IsPublic == true`), and active services (`Service.IsActive == true`) with direct booking links.
  - **Involved**: `HomeController` / `PublicClinicController`, `IUnitOfWork`, `ClinicSettings`, `Doctor`, `Service`, `Appointment`.
  - **Manual Test**: Navigate to `/` or `/clinic/medicare-clinic`; verify doctors and services render.
- **1.2 Online Booking (`/book`, `/clinic/{slug}/book`)**:
  - **What it does**: Patient enters `PatientName`, Egyptian mobile (`PhoneNormalizer.IsValidEgyptian`), selects `DoctorId`, `ServiceId`, date, and an available slot fetched from `GET /api/slots`. If `ClinicSettings.DepositEnabled` is true, selects `DepositMethod`.
  - **Internal Flow**: Validates via `PublicBookVmValidator` → `AppointmentService.BookAsync` (checks `TimeOff`, overlapping non-cancelled appointments, max 2 active future appointments per phone, generates `MC-XXXXXX` code, creates `Appointment` + `Invoice` in a DB transaction, notifies SignalR `Reception` and `Doctor_{id}`).
  - **Dependencies**: `WorkingHour`, `TimeOff`, `Service`, `ClinicSettings`, `Patient`, `Appointment`, `Invoice`.
- **1.3 Booking Confirmation (`/booking/confirmation/{id}`)**:
  - **What it does**: Shows the `MC-XXXXXX` code, a `https://wa.me/{phone}?text=تأكيد حجز {code}` button, appointment details, status badge, and deposit instructions if `DepositStatus == Pending`.
- **1.5 & 1.6 Theme & Language Switching**:
  - **Theme**: Toggles `data-theme="dark|light"` on `<html>` persisted in `localStorage("mc_theme")`.
  - **Language**: Toggles `mc_lang` (`ar`/`en`), switches `dir="rtl|ltr"` and Bootstrap RTL/LTR stylesheet, and translates elements with `data-i18n` attributes (note: many Arabic strings in Razor views without `data-i18n` remain in Arabic when switched to English, hence *Partially Implemented* for full-site translation).

---

## 2. Authentication & Profile Features

| # | Feature | Status | Location | Roles |
|---|---|---|---|---|
| 2.1 | Staff Login | Fully Implemented | `AccountController.Login`, `Views/Account/Login.cshtml` | Anonymous |
| 2.2 | Staff Logout | Fully Implemented | `AccountController.Logout` | Authenticated |
| 2.3 | Forgot & Reset Password | Partially Implemented | `AccountController.ForgotPassword`, `ResetPassword`, `SendGridEmailService` | Anonymous |
| 2.4 | Lockout & Access Denied Pages | Fully Implemented | `AccountController.Lockout`, `AccessDenied` | All |
| 2.5 | Staff Profile & Password Change | Fully Implemented | `AccountController.Profile`, `Views/Account/Profile.cshtml` | `Admin`, `Doctor`, `Reception` |

- **2.3 Forgot & Reset Password**:
  - Generates Identity reset token and calls `IEmailSender.SendAsync`. If `SendGrid:ApiKey` is empty (default), `SendGridEmailService` only logs an informational message and does **not** send an email or expose the reset link, making self-service reset non-functional without a real SendGrid key.

---

## 3. Reception Portal (`/Reception/Dashboard`)

| # | Feature | Status | Location | Roles |
|---|---|---|---|---|
| 3.1 | Daily Reception Board & KPI Counters | Fully Implemented | `Reception/DashboardController.Index`, `GetBoardPartial`, `GetPendingBoardPartial`, `GetDayCounters` | `Reception`, `Admin` |
| 3.2 | Pending Confirmations Section (`بانتظار التأكيد`) | Fully Implemented | `_PendingBoardRows.cshtml`, `ConfirmAppointment`, `ConfirmDeposit`, `WaiveDeposit`, `CancelAppointment` | `Reception`, `Admin` |
| 3.3 | Patient Check-In & Queue Numbering | Fully Implemented | `Reception/DashboardController.CheckIn`, `AppointmentService.CheckInAsync` | `Reception`, `Admin` |
| 3.4 | Payment Collection Modal (`تحصيل المتبقي`) | Fully Implemented | `Reception/DashboardController.RecordPayment`, `BillingService.RecordPaymentAsync` | `Reception`, `Admin` |
| 3.5 | Quick Book / Walk-in with Vitals & Atomic Payment | Fully Implemented | `Reception/DashboardController.QuickBook`, `GetSuggestedStart`, `GetSlots`, `SearchPatients`, `LookupPatientByPhone` | `Reception`, `Admin` |
| 3.6 | Patient Directory & Patient File Edit | Fully Implemented | `Reception/DashboardController.Patients`, `PatientDetails`, `UpdatePatient`, `DownloadPrescription` | `Reception`, `Admin` |
| 3.7 | Appointment Rescheduling UI | Partially Implemented | `AppointmentService.RescheduleAsync` exists in Application layer, **no UI/Controller action** exposes it | — |

---

## 4. Doctor Portal (`/Doctor/Dashboard` & `/Doctor/Visit`)

| # | Feature | Status | Location | Roles |
|---|---|---|---|---|
| 4.1 | Doctor Daily Queue & Monthly Calendar Picker | Fully Implemented | `Doctor/DashboardController.Index`, `GetAppointmentDates` | `Doctor`, `Admin` |
| 4.2 | One-Click Start Visit & Focus Mode | Fully Implemented | `Doctor/DashboardController.StartVisit`, `Doctor/VisitController.Index` | `Doctor`, `Admin` |
| 4.3 | Clinical Notes, Diagnosis & Voice Note Upload | Fully Implemented | `Doctor/VisitController.SaveVisit`, `VisitService.SaveVisitAsync` | `Doctor`, `Admin` |
| 4.4 | Medical Attachments Upload (Lab/Xray/Report) | Fully Implemented | `Doctor/VisitController.UploadAttachment`, `VisitService.AddAttachmentAsync` | `Doctor`, `Admin` |
| 4.5 | Patient Medical Timeline | Fully Implemented | `VisitService.GetPatientTimelineAsync`, `Visit/Index.cshtml` | `Doctor`, `Admin` |
| 4.6 | 3-Step Prescription Builder & Custom Drug Modal | Fully Implemented | `Doctor/VisitController.SearchBrands`, `GetDosageForms`, `GetDrugs`, `QuickAddCustomDrug`, `SavePrescription` | `Doctor`, `Admin` |
| 4.7 | Finish Visit, Auto-Print A4 & WhatsApp PDF Send | Fully Implemented | `Doctor/VisitController.FinishVisit`, `Print`, `PrescriptionPdf`, `QuestPdfService` | `Doctor`, `Admin` |
| 4.8 | Cancel Visit from Doctor Workspace | Fully Implemented | `Doctor/VisitController.CancelVisit` | `Doctor`, `Admin` |
| 4.9 | Doctor Personal Schedule (Add Working Hours & TimeOff) | Partially Implemented | `Doctor/DashboardController.Schedule`, `AddWorkingHour`, `AddTimeOff` (can add, cannot delete from Doctor UI) | `Doctor`, `Admin` |
| 4.10 | Doctor Patients List & Read-Only Patient File | Fully Implemented | `Doctor/DashboardController.Patients`, `PatientDetails` | `Doctor`, `Admin` |

---

## 5. Admin Portal (`/Admin/*`)

| # | Feature | Status | Location | Roles |
|---|---|---|---|---|
| 5.1 | Admin Dashboard KPIs & Navigation | Fully Implemented | `Admin/DashboardController.Index` | `Admin` |
| 5.2 | Clinic Settings, Deposit Policy & Brand Images | Fully Implemented | `Admin/SettingsController.Index` | `Admin` |
| 5.3 | Services & Pricing (List, Create, Toggle Active) | Partially Implemented | `Admin/ServicesController` (`Edit` POST exists in controller, **no Edit UI** in `Services/Index.cshtml`) | `Admin` |
| 5.4 | User Management & Doctor Rx Template/Signature | Partially Implemented | `Admin/UsersController` (Create, Edit, ToggleActive; no Delete, no Password Reset, Edit doesn't create Doctor/Receptionist on role change) | `Admin` |
| 5.5 | Working Hours & Vacations Management | Fully Implemented | `Admin/SchedulesController` (`WorkingHours`, `Vacations` with appointment conflict warning) | `Admin` |
| 5.6 | Audit Logs Viewer | Partially Implemented | `Admin/AuditLogsController.Index` (shows summary columns, hides `OldJson`/`NewJson` details) | `Admin` |

---

## 6. Cross-Cutting & Background Features

| # | Feature | Status | Location | Roles |
|---|---|---|---|---|
| 6.1 | Internal Staff Real-Time Chat | Fully Implemented | `StaffChatController`, `StaffChatService`, `Views/Shared/_StaffChatWidget.cshtml`, `ReceptionHub` | `Admin`, `Doctor`, `Reception` |
| 6.2 | WhatsApp Cloud Bot Engine | Fully Implemented | `WhatsAppWebhookController`, `BotFlowEngine`, `WhatsAppCloudService` / `MockWhatsAppService` | External (Meta Webhook) |
| 6.3 | Automatic Pending Booking Expiry | Fully Implemented | `PendingExpiryHostedService` (1-min timer) + `AppointmentService.ExpireStalePendingAsync` | System Background |
| 6.4 | Real-Time Queue Sync (SignalR) | Fully Implemented | `ReceptionHub`, `SignalRRealtimeNotifier` | `Reception`, `Doctor` |
