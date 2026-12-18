# Module 04: Patient CRM & Billing / Payments

## A. Module Overview

### What Does This Module Do?
This module manages the clinic's patient master records (`Patient`) and financial billing/payment lifecycle (`Invoice`). It handles Egyptian mobile phone normalization (`PhoneNormalizer`), phone verification propagation, patient search/autocomplete, demographic and medical profile updates (age, gender, blood type, allergies, chronic conditions, guardian/dependents), invoice generation per appointment, partial/full payment collection, deposit confirmation/waiving, and daily revenue aggregation.

### Why Does the System Need It?
Patients book across multiple channels (Reception, Web, WhatsApp), often sharing a family phone number (parent + dependents). MediCare needs consistent patient deduplication/lookup by normalized phone + name, along with accurate financial tracking of deposits, partial payments, and daily cash/digital collections.

### Business Problems Solved
- **Phone Number Standardization**: `PhoneNormalizer.NormalizeEgyptian` converts `01XXXXXXXXX`, `1XXXXXXXXX`, or `00201XXXXXXXXX` into `+201XXXXXXXXX` so patient lookup and WhatsApp matching never fail due to formatting differences.
- **Family/Multi-Patient Phone Support**: Allows multiple `Patient` records (e.g., parent and child via `GuardianPatientId`) to share one phone number while distinguishing individuals by `FullName`, and propagates `IsPhoneVerified = true` across matching phone records.
- **Accurate Partial & Full Invoicing**: `Invoice.ApplyPayment` tracks `Paid`, `Remaining`, `Status` (`Unpaid`, `Partial`, `Paid`), `PaymentMethod`, and concatenated payment notes.
- **Deposit-to-Invoice Synchronization**: Paying or confirming a deposit automatically updates both `Appointment.DepositStatus` and the linked `Invoice`, and transitions `Pending` appointments to `Confirmed`.

### Main Responsibilities
1. Patient lookup, search, profile listing, details aggregation, and demographic updates.
2. Egyptian phone validation & normalization (`PhoneNormalizer`).
3. Invoice creation (`GetOrCreateAppointmentInvoiceAsync`), payment recording (`RecordPaymentAsync`), and daily revenue reporting (`GetTodayCollectedAsync`).
4. Reception deposit confirmation (`ConfirmDeposit`) and deposit waiving (`WaiveDeposit`) endpoints.

---

## B. Complete Feature Breakdown

| Feature | Purpose | User Interaction |
|---|---|---|
| **Phone Lookup & Autocomplete** | Finds existing patients by Egyptian phone number (for QuickBook auto-fill) or by name/phone search term. | Reception UI calls `/Reception/Dashboard/LookupPatientByPhone` and `SearchPatients`. |
| **Patient Directory & Profile** | Lists patients (top 100) with search, and shows full patient history (appointments, invoices, prescriptions). | Reception uses `/Reception/Dashboard/Patients` & `PatientDetails`; Doctor uses `/Doctor/Dashboard/Patients` & `PatientDetails`. |
| **Update Patient Profile** | Updates patient name, normalized phone, age (0–120), gender, blood type, and chronic conditions; propagates phone verification. | Reception submits `POST /Reception/Dashboard/UpdatePatient`. |
| **Record Payment** | Records full or partial payment (`Cash`, `VodafoneCash`, `InstaPay`, `BankTransfer`, `Card`) against an appointment's invoice, auto-confirming deposit if threshold met. | Reception submits `POST /Reception/Dashboard/RecordPayment`. |
| **Confirm / Waive Deposit** | Marks a pending deposit as `Paid` (applying payment to `Invoice`) or `Waived` (setting `DepositAmount = 0`), transitioning `Pending -> Confirmed`. | Reception submits `POST /Reception/Dashboard/ConfirmDeposit` or `WaiveDeposit`. |
| **Daily Revenue Calculation** | Sums `Invoice.Paid` where `PaidAt` falls on the selected date. | Displayed on Reception Dashboard (`GetTodayCollectedAsync` / `GetReceptionTodayBoardAsync`). |

---

## C. Complete Code Structure

### Domain Layer (`MediCare.Domain`)
- `Entities/Patient.cs`: Patient master entity (`Phone`, `IsPhoneVerified`, `FullName`, `Age`, `Gender`, `BloodType`, `Allergies`, `ChronicConditions`, `GuardianPatientId`, `Dependents`).
- `Entities/Invoice.cs`: Financial invoice entity with `ApplyPayment(decimal amount, PaymentMethod method, string? note = null)` domain method.
- `Enums/InvoiceStatus.cs`: `Unpaid`, `Partial`, `Paid`.
- `Enums/DepositStatus.cs`: `NotRequired`, `Pending`, `Paid`, `Waived`.
- `Enums/PaymentMethod.cs`: `Cash`, `VodafoneCash`, `InstaPay`, `BankTransfer`, `Card`.

### Application Layer (`MediCare.Application`)
- `Interfaces/ServiceInterfaces.cs`: Defines `IBillingService`.
- `Services/BillingService.cs`: Implements `GetOrCreateAppointmentInvoiceAsync`, `RecordPaymentAsync`, `GetTodayCollectedAsync`.
- `Common/PhoneNormalizer.cs`: Static helper with `NormalizeEgyptian(string)` and `IsValidEgyptian(string)` using compiled regex `^\+201[0125][0-9]{8}$`.
- `DTOs/AppointmentDtos.cs`: Contains `RecordPaymentDto`.
- `Validators/MedicalAndBillingValidators.cs`: Contains `RecordPaymentDtoValidator`.

### Infrastructure Layer (`MediCare.Infrastructure`)
- `Persistence/Configurations/BillingConfiguration.cs`: EF Core configuration for `Invoice`.
- `Persistence/Configurations/IdentityAndPeopleConfiguration.cs`: Contains EF Core configuration for `Patient` (including `IX_Patients_Phone` and self-referencing `GuardianPatientId`).

### Web Layer (`MediCare.Web`)
- `Areas/Reception/Controllers/DashboardController.cs`: Owns Patient CRM & Billing endpoints:
  - `ConfirmDeposit`, `WaiveDeposit`, `RecordPayment`
  - `LookupPatientByPhone`, `SearchPatients`, `Patients`, `PatientDetails`, `UpdatePatient`
  *(Note: `DashboardController.cs` is a composite controller shared with Module 2 and Module 3.)*
- `Areas/Doctor/Controllers/DashboardController.cs`: Read-only patient views (`Patients`, `PatientDetails`) for doctors.
- `Areas/Reception/Models/ReceptionViewModels.cs`: `EditPatientVm` (and `QuickBookVm` / `QuickBookVmValidator` shared with Module 2).

---

## D. Detailed Code Explanation

### 1. `Invoice` Entity (`MediCare.Domain/Entities/Invoice.cs`)
- **`ApplyPayment(decimal amount, PaymentMethod method, string? note = null)`**:
  - Adds `amount` to `Paid`.
  - Computes `Remaining = Math.Max(0, Total - Paid)`.
  - Sets `Method = method` and `PaidAt = DateTime.UtcNow`.
  - Appends `note` (trimmed) using `" | "` separator if an existing note is present.
  - Updates `Status`: `Remaining <= 0 ? InvoiceStatus.Paid : (Paid > 0 ? InvoiceStatus.Partial : InvoiceStatus.Unpaid)`.

### 2. `BillingService` (`MediCare.Application/Services/BillingService.cs`)
- **Dependencies**: `IUnitOfWork`, `IAppointmentStateMachine`, `IRealtimeNotifier`.
- **`GetOrCreateAppointmentInvoiceAsync(int appointmentId)`**:
  - Queries `Invoice` by `AppointmentId`. If found, returns it.
  - Otherwise loads `Appointment` with `Service`, creates a new `Invoice` with `Total = appointment.Service.Price`, `Remaining = appointment.Service.Price`, `Status = InvoiceStatus.Unpaid`, saves, and returns it.
- **`RecordPaymentAsync(RecordPaymentDto dto)`**:
  1. Calls `GetOrCreateAppointmentInvoiceAsync(dto.AppointmentId)` and loads `Appointment`.
  2. Throws `InvalidOperationException` if `invoice.Remaining <= 0` (already paid) or `dto.Amount > invoice.Remaining` (overpayment).
  3. Calls `invoice.ApplyPayment(dto.Amount, dto.Method, dto.Note)`.
  4. If `appointment.DepositStatus == DepositStatus.Pending && invoice.Paid >= appointment.DepositAmount`:
     - Sets `appointment.DepositStatus = DepositStatus.Paid` and `appointment.DepositMethod = dto.Method`.
     - If `appointment.Status == AppointmentStatus.Pending`, calls `_stateMachine.Transition(appointment, AppointmentStatus.Confirmed)`.
  5. Saves via `_unitOfWork.SaveChangesAsync()`, notifies SignalR (`NotifyQueueUpdatedAsync`), and returns the updated `Invoice`.
- **`GetTodayCollectedAsync(DateOnly date)`**:
  - Sums `Invoice.Paid` for `[date 00:00, date+1 00:00)` using `AsNoTracking()`.

### 3. `PhoneNormalizer` (`MediCare.Application/Common/PhoneNormalizer.cs`)
- Strips all non-digit characters.
- Converts `0020...` (14 digits) -> `20...`, `01...` (11 digits) -> `201...`, `1...` (10 digits) -> `201...`, and prepends `+`.
- `IsValidEgyptian` checks against `^\+201[0125][0-9]{8}$`.

### 4. Patient & Billing Actions in `Reception/DashboardController`
- **`LookupPatientByPhone(string phone)`**: Validates via `PhoneNormalizer.IsValidEgyptian`, normalizes, and returns matching `Patient` list as JSON.
- **`SearchPatients(string term)`**: Requires at least 2 characters; searches `FullName` or `Phone` (both raw and normalized) and returns up to 15 records.
- **`UpdatePatient(EditPatientVm model)`**: Validates `Age` in `0..120`, normalizes phone, updates fields, and if `!patient.IsPhoneVerified`, checks if any other `Patient` with the same normalized phone is verified and propagates `IsPhoneVerified = true`.
- **`RecordPayment`, `ConfirmDeposit`, `WaiveDeposit`**: Delegate to `IBillingService` / `IAppointmentService`, log each financial action via `IAuditService`, and redirect back to the board with `TempData["Success"]` or `TempData["Error"]`.

---

## E. Database Explanation

| Table | Key Columns & Constraints | Relationships |
|---|---|---|
| `Patients` | `Id` (PK), `Phone` (max 20, req, **indexed** `IX_Patients_Phone`), `IsPhoneVerified` (bool), `FullName` (max 200, req), `Age` (int?), `Gender` (max 20), `BloodType` (max 10), `Allergies` (max 1000), `ChronicConditions` (max 1000), `GuardianPatientId` (FK?) | Self-referencing 1:N (`GuardianPatient` -> `Dependents`, `Restrict`); 1:N `Appointments`, `Visits`, `Prescriptions`, `Invoices` |
| `Invoices` | `Id` (PK), `AppointmentId` (FK, **unique** `IX_Invoices_AppointmentId`), `PatientId` (FK), `Total` (decimal 18,2), `Paid` (decimal 18,2), `Remaining` (decimal 18,2), `Method` (int?), `Status` (int), `IssuedAt`, `PaidAt`, `Note` (max 500) | 1:1 `Appointments` (`Restrict`); N:1 `Patients` (`Restrict`) |

---

## F. API & Endpoint Documentation

| HTTP | Route | Purpose | Parameters / Body | Auth | Responses / Errors |
|---|---|---|---|---|---|
| `GET` | `/Reception/Dashboard/LookupPatientByPhone` | Exact normalized phone lookup | `phone` (query) | `Reception,Admin` | `200 JSON { found, patients }` |
| `GET` | `/Reception/Dashboard/SearchPatients` | Autocomplete search (min 2 chars) | `term` (query) | `Reception,Admin` | `200 JSON` array (max 15) |
| `GET` | `/Reception/Dashboard/Patients` | Patient directory (max 100) | `search` (query, opt) | `Reception,Admin` | `200 View` |
| `GET` | `/Reception/Dashboard/PatientDetails/{id}` | Full patient record + history | `id` (route) | `Reception,Admin` | `200 View` or `404` |
| `POST` | `/Reception/Dashboard/UpdatePatient` | Update patient demographics | `EditPatientVm` + AntiForgery | `Reception,Admin` | `302 PatientDetails` or `404` |
| `POST` | `/Reception/Dashboard/RecordPayment` | Record full/partial payment | `appointmentId`, `amount`, `method`, `note` + AntiForgery | `Reception,Admin` | `302 Index` (TempData Error on invalid/overpayment) |
| `POST` | `/Reception/Dashboard/ConfirmDeposit` | Confirm deposit payment | `appointmentId`, `method` + AntiForgery | `Reception,Admin` | `302 Index` |
| `POST` | `/Reception/Dashboard/WaiveDeposit` | Waive required deposit | `appointmentId` + AntiForgery | `Reception,Admin` | `302 Index` |
| `GET` | `/Doctor/Dashboard/Patients` | Doctor's patients list | `doctorId`, `search` (opt) | `Doctor,Admin` | `200 View` or `404` |
| `GET` | `/Doctor/Dashboard/PatientDetails/{id}` | Doctor's view of patient record | `id` (route) | `Doctor,Admin` | `200 View` or `404` |

---

## G. Real Execution Flow

### Scenario: Receptionist Collects a Remaining Balance on a Partial Invoice
1. Patient arrives with a `Pending` appointment (service price 500 EGP, deposit 100 EGP unpaid, `Invoice.Remaining = 500`).
2. Receptionist submits `POST /Reception/Dashboard/RecordPayment` with `appointmentId = 15`, `amount = 500`, `method = PaymentMethod.Cash`, `note = "دفع كامل بالاستقبال"`.
3. `DashboardController.RecordPayment` validates `appointmentId > 0 && amount > 0` and calls `_billingService.RecordPaymentAsync(dto)`.
4. `BillingService.RecordPaymentAsync` loads the `Invoice` and `Appointment`, verifies `amount <= invoice.Remaining`, and calls `invoice.ApplyPayment(500, Cash, note)` (`Paid = 500`, `Remaining = 0`, `Status = InvoiceStatus.Paid`).
5. Because `appointment.DepositStatus == DepositStatus.Pending` and `invoice.Paid >= appointment.DepositAmount`, `BillingService` marks `DepositStatus = DepositStatus.Paid`, `DepositMethod = Cash`, and transitions `Appointment.Status` from `Pending` to `Confirmed` via `_stateMachine.Transition`.
6. Changes are saved via `_unitOfWork.SaveChangesAsync()`, SignalR `NotifyQueueUpdatedAsync` updates the Reception & Doctor boards, and `DashboardController` logs `"RecordPayment"` to `AuditLogs` before redirecting with `TempData["Success"]`.

---

## H. Testing Guide

| Category | Test Case | Expected Result |
|---|---|---|
| **Positive** | `PhoneNormalizer.NormalizeEgyptian("01012345678")` | Returns `"+201012345678"` and `IsValidEgyptian` returns `true`. |
| **Positive** | `RecordPaymentAsync` with partial amount (200 of 500) | `Invoice.Paid == 200`, `Remaining == 300`, `Status == InvoiceStatus.Partial`. |
| **Negative** | `RecordPaymentAsync` with `amount > invoice.Remaining` | Throws `InvalidOperationException("المبلغ المدفوع يتجاوز المبلغ المتبقي على الفاتورة.")`. |
| **Negative** | `RecordPaymentAsync` on an already `Paid` invoice (`Remaining <= 0`) | Throws `InvalidOperationException("هذه الفاتورة مدفوعة بالكامل بالفعل.")`. |
| **Validation** | `UpdatePatient` submitted with `Age = 150` | Redirects with `TempData["Error"] = "السن يجب أن يكون بين 0 و 120."`. |
| **Authorization** | `Doctor` user calls `POST /Reception/Dashboard/RecordPayment` | Returns `403` / `AccessDenied`. |
| **Database** | Attempt to insert a second `Invoice` for the same `AppointmentId` | Blocked by unique index `IX_Invoices_AppointmentId`. |
