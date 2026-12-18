# MediCare – Admin Dashboard Deep Audit & Improvement Guide

## 1. Overview
The Admin Dashboard is located under the `Admin` area (`/Admin/*`) and is protected at the controller level by `[Area("Admin")]` and `[Authorize(Roles = AppRoles.Admin)]`.

---

## 2. Existing Admin Modules

### 2.1 Dashboard Home (`/Admin/Dashboard/Index`)
- **Controller**: `MediCare.Web/Areas/Admin/Controllers/DashboardController.cs`
- **What it does**: Displays 3 KPI counters and 6 quick-navigation links to Admin sub-modules.
- **Data Viewed**:
  - `DoctorsCount`: Total rows in `Doctors`.
  - `ServicesCount`: Active rows in `Services` (`IsActive == true`).
  - `TodayBookingsCount`: Appointments scheduled for `DateTime.Today` (`StartAt >= dayStart && StartAt < dayEnd`).
- **Database Tables Read**: `Doctors`, `Services`, `Appointments`.

### 2.2 Clinic Settings & Deposit Policy (`/Admin/Settings/Index`)
- **Controller**: `MediCare.Web/Areas/Admin/Controllers/SettingsController.cs`
- **Actions**:
  - `GET /Admin/Settings`: Loads the single `ClinicSettings` row into `ClinicSettingsVm`.
  - `POST /Admin/Settings`: Validates via `ClinicSettingsVmValidator`, updates `ClinicSettings`, optionally overwrites `wwwroot/images/hero-doctor.png` and `wwwroot/images/clinic-logo.png`, saves changes, and logs `UpdateClinicSettings` to `AuditLogs`.
- **Editable Fields**: `ClinicName`, `Address`, `Phone`, `WhatsAppPhoneNumberId`, `DepositEnabled`, `DepositPercent` (0–100), `CashInstructions`, `VodafoneCashInstructions`, `InstaPayInstructions`, `BankTransferInstructions`, `CancelWindowHours` (0–168), `PendingExpiryMinutes` (5–1440), `PublicSlug`, `SeoTitle`, `HeroDoctorImage`, `ClinicLogoImage`.
- **Database Tables Affected**: `ClinicSettings`, `AuditLogs`.

### 2.3 Services & Pricing (`/Admin/Services/Index`)
- **Controller**: `MediCare.Web/Areas/Admin/Controllers/ServicesController.cs`
- **Actions**:
  - `GET /Admin/Services`: Lists all `Service` rows.
  - `POST /Admin/Services/Create`: Creates a new active `Service` (`Name`, `Duration > 0`, `Price >= 0`).
  - `POST /Admin/Services/Edit`: Updates `Name`, `Duration`, `Price` (**Note**: No Edit button/form exists in `Services/Index.cshtml`).
  - `POST /Admin/Services/ToggleActive`: Toggles `Service.IsActive`.
- **Database Tables Affected**: `Services`. (Does not write to `AuditLogs`).

### 2.4 Users & Doctor Prescription Templates (`/Admin/Users/*`)
- **Controller**: `MediCare.Web/Areas/Admin/Controllers/UsersController.cs`
- **Actions**:
  - `GET /Admin/Users`: Lists all `ApplicationUser` accounts with their primary role and `IsActive` status.
  - `GET/POST /Admin/Users/Create`: Validates `CreateUserVm` (`CreateUserVmValidator`), normalizes phone (`PhoneNormalizer.NormalizeEgyptian`), creates `ApplicationUser`, assigns role (`Admin`, `Doctor`, or `Reception`). If `Doctor`, creates `Doctor` profile and saves optional `SignatureImage` / `PrescriptionTemplateImage` to `wwwroot/uploads/doctors/{signatures|templates}/`. If `Reception`, creates `Receptionist` profile. Logs `CreateUser` to `AuditLogs`.
  - `GET/POST /Admin/Users/Edit/{id}`: Updates `FullName`, `PhoneNumber`, `IsActive`, `Role`, and (for `Doctor`) `Specialty`, `SignatureImage` / `RemoveSignature`, `PrescriptionTemplateImage` / `RemovePrescriptionTemplate`, `TemplateTopMm` (0–120), `TemplateBottomMm` (0–120), `TemplateSideMm` (0–60), `TemplateHasSignature` with a live A4 safe-area overlay preview. Logs `EditUser` to `AuditLogs`.
  - `POST /Admin/Users/ToggleActive/{id}`: Toggles `ApplicationUser.IsActive`.
- **Database Tables Affected**: `AspNetUsers`, `AspNetUserRoles`, `Doctors`, `Receptionists`, `AuditLogs`.

### 2.5 Schedules & Vacations (`/Admin/Schedules/WorkingHours`, `/Admin/Schedules/Vacations`)
- **Controller**: `MediCare.Web/Areas/Admin/Controllers/SchedulesController.cs`
- **Actions**:
  - `GET /Admin/Schedules/WorkingHours?doctorId=...`: Lists `WorkingHour` shifts for selected doctor.
  - `POST /Admin/Schedules/AddWorkingHour`: Validates `EndTime > StartTime` and checks `WorkingHour.Overlaps()`, then adds shift (`DayOfWeek`, `StartTime`, `EndTime`, `BreakStart`, `BreakEnd`).
  - `POST /Admin/Schedules/DeleteWorkingHour`: Removes a `WorkingHour` row.
  - `GET /Admin/Schedules/Vacations`: Lists all `TimeOff` records.
  - `POST /Admin/Schedules/AddVacation`: Checks for non-cancelled `Appointment` conflicts in `[FromDate, ToDate]`. If conflicts exist and `ForceCreate == false`, re-renders view with conflict list; otherwise inserts `TimeOff`.
  - `POST /Admin/Schedules/DeleteVacation`: Removes a `TimeOff` row.
- **Database Tables Affected**: `WorkingHours`, `TimeOffs` (reads `Doctors`, `Appointments`, `Patients`).

### 2.6 Audit Logs (`/Admin/AuditLogs/Index`)
- **Controller**: `MediCare.Web/Areas/Admin/Controllers/AuditLogsController.cs`
- **Actions**: `GET /Admin/AuditLogs?entity=...` displays the latest 150 `AuditLog` entries (`At`, `User.FullName`, `Action`, `Entity`, `EntityId`).
- **Database Tables Read**: `AuditLogs`, `AspNetUsers`.

---

## 3. Missing Administrative Modules
The following modules **do not exist** in the Admin Dashboard:
1. **Financial & Revenue Reporting** (daily/monthly revenue, unpaid/partial invoices, payment method breakdown, refunds/adjustments).
2. **Appointments Management & Oversight** (global calendar, search/filter all appointments, reschedule, bulk cancel).
3. **Patients Management** (Admin has no dedicated `/Admin/Patients` module, though Admin can access `/Reception/Dashboard/Patients`).
4. **Medical Records & Prescriptions Oversight** (no Admin view for visits/prescriptions or drug catalog management).
5. **Doctor Profile Management** (no Admin UI to edit `Doctor.IsPublic`, `SlotMinutes`, `AvgConsultMinutes`, `Bio`, or `WhatsAppPhone` after creation).
6. **Admin Password Reset / User Deletion**.
7. **WhatsApp Conversation Monitor** (no UI to view `WhatsAppConversations` / `WhatsAppMessages` or `TalkingToReception` requests).

---

## 4. Admin Dashboard Readiness & Prioritized Recommendations

### Assessment: Is the current Admin Dashboard sufficient for operating a real clinic?
**Not fully.** It is sufficient for **initial clinic setup** (branding, services, staff accounts, doctor shifts/vacations, and basic audit viewing), but **insufficient for day-to-day clinic administration and financial oversight**. An administrator must currently switch to the Reception/Doctor areas for patient/appointment visibility and has no financial reporting, invoice management, or WhatsApp inbox.

### Prioritized Recommendations (Advisory Only)

| Priority | Category | Recommendation |
|---|---|---|
| **P0 – Critical** | Financial / Billing | Add a **Financial & Invoices Dashboard** showing daily/monthly collections, unpaid/partial balances, payment method breakdown, and invoice audit trail. |
| **P0 – Critical** | Security / User Mgmt | Add **Admin Password Reset** (or temporary password generation) for staff accounts, and fix `UsersController.Edit` to provision `Doctor`/`Receptionist` rows when a user's role is changed. |
| **P0 – Critical** | Security / Validation | Add file-type/size validation on `SettingsController` image uploads (`HeroDoctorImage`, `ClinicLogoImage`) and `EditUserVmValidator` on `UsersController.Edit`. |
| **P1 – High** | Services | Wire up the **Edit Service** modal/form in `Areas/Admin/Views/Services/Index.cshtml` to the existing `ServicesController.Edit` POST endpoint. |
| **P1 – High** | Doctor Settings | Expose `IsPublic`, `SlotMinutes`, `AvgConsultMinutes`, `Bio`, and `WhatsAppPhone` in `Admin/Users/Edit` so doctors can be edited after creation. |
| **P1 – High** | WhatsApp Operations | Add a **WhatsApp Conversations & Escalations** view so Reception/Admin can see and respond to patients in `TalkingToReception` state. |
| **P2 – Medium** | Audit Logs | Add a modal/drawer in `AuditLogs/Index.cshtml` to inspect `OldJson` and `NewJson`, plus pagination and date/user/action filters. |
| **P2 – Medium** | Reporting | Add **Clinic Analytics** (no-show/cancellation rates, doctor utilization, top services, export to Excel via existing `ClosedXML` package). |
| **P3 – Optional** | UX | Add a **Drug Catalog Management** page (manage `DrugBrands`, `DosageForms`, and custom `Drugs`) and an Admin global appointment search. |
