# Module 02: Scheduling, Appointments & Queue Management

## A. Module Overview

### What Does This Module Do?
This module is the operational core of MediCare. It manages doctor weekly working hours (`WorkingHour`), doctor vacations/time-off (`TimeOff`), real-time available slot calculation, smart next-suggested-start computation for walk-in/reception bookings, multi-channel appointment booking (`Web`, `Reception`, `WhatsApp`), the appointment lifecycle state machine (`AppointmentStateMachine`), patient check-in and live FIFO queue ordering, automatic expiration of stale pending bookings (`PendingExpiryHostedService`), and the public booking portal.

### Why Does the System Need It?
A clinic cannot operate without preventing double-bookings, respecting doctor working hours and vacations, enforcing valid state transitions (`Pending -> Confirmed -> CheckedIn -> InProgress -> Completed`), and keeping the reception and doctor boards synchronized in real time.

### Business Problems Solved
- **Double-Booking Prevention**: Enforces both application-level overlap checks and a SQL Server filtered unique index (`IX_Appointments_DoctorId_StartAt` where `[Status] <> 5`).
- **Abuse Prevention on Public Channels**: Limits non-reception channels (`Web`, `WhatsApp`) to a maximum of 2 active future appointments per patient phone number.
- **Automated No-Show/Unverified Cleanup**: `PendingExpiryHostedService` runs every minute to cancel `Pending` appointments older than `ClinicSettings.PendingExpiryMinutes`.
- **Smart Walk-In Scheduling**: `GetSuggestedStartDetailsAsync` finds the next conflict-free slot after the latest appointment, skipping breaks and shift gaps.
- **Fair Queue Ordering**: Orders checked-in patients by `CheckedInAt ?? StartAt`, then `StartAt`, then `Id`.

### Main Responsibilities
1. Doctor schedule (`WorkingHour`) and vacation (`TimeOff`) management with overlap/conflict detection.
2. Slot generation (`GetSlotsAsync`), available days lookup (`GetAvailableDaysAsync`), and suggested start calculation (`GetSuggestedStartDetailsAsync`).
3. Transactional appointment booking (`BookAsync`) creating both `Appointment` and `Invoice` atomically.
4. State transitions (`ConfirmAsync`, `ConfirmByVerificationCodeAsync`, `RescheduleAsync`, `CancelAsync`, `CheckInAsync`, `StartVisitAsync`, `CompleteVisitAsync`).
5. Reception & Doctor daily board queries and background pending-expiry processing.

---

## B. Complete Feature Breakdown

| Feature | Purpose | User Interaction |
|---|---|---|
| **Working Hours Management** | Defines recurring weekly shifts (`DayOfWeek`, `StartTime`, `EndTime`, optional `BreakStart`/`BreakEnd`) per doctor. | Admin uses `/Admin/Schedules/WorkingHours`; Doctor uses `/Doctor/Dashboard/Schedule`. |
| **Vacations / Time-Off** | Blocks date ranges (`FromDate`..`ToDate`) for a doctor; Admin view warns about conflicting existing appointments unless `ForceCreate` is checked. | Admin uses `/Admin/Schedules/Vacations`; Doctor uses `/Doctor/Dashboard/Schedule`. |
| **Available Slots API** | Returns time slots for a doctor, date, and optional service duration, marking past or booked slots unavailable. | Called by public booking UI (`/api/slots`), Reception QuickBook (`/Reception/Dashboard/GetSlots`), and WhatsApp Bot. |
| **Public Booking Portal** | Allows patients to browse `/clinic/{slug}`, book at `/book`, and view WhatsApp verification instructions at `/booking/confirmation/{id}`. | Patients use `PublicClinicController` (`Index`, `Book`, `BookingConfirmation`). |
| **Reception QuickBook & Board** | Receptionist books walk-in/phone appointments with optional immediate check-in, vitals capture, and initial payment; manages today's and pending boards. | Receptionist uses `/Reception/Dashboard` (`Index`, `QuickBook`, `ConfirmAppointment`, `CheckIn`, `CancelAppointment`). |
| **Doctor Queue & Calendar** | Displays doctor's daily queue (`Confirmed`, `CheckedIn`, `InProgress`), completed list, and monthly appointment counts per date; starts visits. | Doctor uses `/Doctor/Dashboard` (`Index`, `GetAppointmentDates`, `StartVisit`). |
| **Verification Code Confirmation** | Confirms `Web` pending bookings (`MC-XXXXXX`) when verified via WhatsApp. | Triggered by `BotFlowEngine` calling `IAppointmentService.ConfirmByVerificationCodeAsync`. |
| **Auto-Expiry Background Job** | Cancels stale `Pending` appointments every 60 seconds and notifies SignalR groups. | `PendingExpiryHostedService` runs automatically in the background. |

---

## C. Complete Code Structure

### Domain Layer (`MediCare.Domain`)
- `Entities/Appointment.cs`: Core appointment entity with vitals (`BloodPressureSystolic`, `BloodPressureDiastolic`, `BloodSugar`, `TemperatureC`), deposit fields, `VerificationCode`, `ConfirmedAt`, `CheckedInAt`, `CancelReason`.
- `Entities/WorkingHour.cs`: Weekly shift entity with `Overlaps(WorkingHour other)` domain method.
- `Entities/TimeOff.cs`: Doctor vacation date range (`FromDate`, `ToDate`, `Reason`).
- `Enums/AppointmentStatus.cs`: `Pending`, `Confirmed`, `CheckedIn`, `InProgress`, `Completed`, `Cancelled`.
- `Enums/BookingSource.cs`: `Web`, `WhatsApp`, `Reception`.
- `Interfaces/IAppointmentStateMachine.cs`: Contract for `CanTransition` and `Transition`.

### Application Layer (`MediCare.Application`)
- `StateMachine/AppointmentStateMachine.cs`: Enforces allowed `AppointmentStatus` transitions and sets `ConfirmedAt`, `CheckedInAt`, and `CancelReason`.
- `Interfaces/ServiceInterfaces.cs`: Defines `IAppointmentService`.
- `Services/AppointmentService.cs`: 800-line service implementing all scheduling, booking, queue, and expiry logic.
- `DTOs/AppointmentDtos.cs`: `SlotDto`, `SuggestedStartResultDto`, `BookAppointmentDto`, `RescheduleAppointmentDto`, `CancelAppointmentDto`, `AppointmentDto`, `ReceptionBoardItemDto`, `ReceptionTodaySummaryDto`.
- `Validators/SchedulingValidators.cs`: `BookAppointmentDtoValidator`, `RescheduleAppointmentDtoValidator`, `CancelAppointmentDtoValidator`.

### Infrastructure Layer (`MediCare.Infrastructure`)
- `Persistence/Configurations/SchedulingAndQueueConfiguration.cs`: EF Core configurations for `Service`, `WorkingHour`, `TimeOff`, and `Appointment`.
- `Services/PendingExpiryHostedService.cs`: `BackgroundService` using `PeriodicTimer(TimeSpan.FromMinutes(1))`.

### Web Layer (`MediCare.Web`)
- `Controllers/PublicClinicController.cs`: Public clinic landing (`/clinic/{slug?}`), `/book`, `/booking/confirmation/{id}`.
- `Controllers/Api/SlotsApiController.cs`: `GET /api/slots` REST endpoint.
- `Models/PublicClinicViewModels.cs`: `PublicClinicLandingVm`, `PublicBookVm`, `PublicBookVmValidator`.
- `Areas/Admin/Controllers/SchedulesController.cs`: Working hours & vacations with conflict detection.
- `Areas/Doctor/Controllers/DashboardController.cs`: Doctor queue, monthly calendar counts, schedule/time-off additions, and `StartVisit`. (Also contains read-only `Patients`/`PatientDetails` actions coordinated with Module 4.)
- `Areas/Reception/Controllers/DashboardController.cs`: Scheduling & board actions (`Index`, `GetBoardPartial`, `GetPendingBoardPartial`, `GetDayCounters`, `ConfirmAppointment`, `CheckIn`, `CancelAppointment`, `QuickBook`, `GetSlots`, `GetSuggestedStart`). *(Composite controller shared with Modules 3 & 4.)*

---

## D. Detailed Code Explanation

### 1. `AppointmentStateMachine` (`MediCare.Application/StateMachine/AppointmentStateMachine.cs`)
- Uses a static `Dictionary<AppointmentStatus, HashSet<AppointmentStatus>>` to define valid transitions:
  - `Pending` -> `Confirmed`, `Cancelled`
  - `Confirmed` -> `Confirmed` (used for rescheduling), `CheckedIn`, `Cancelled`
  - `CheckedIn` -> `InProgress`, `Cancelled`
  - `InProgress` -> `Completed`, `Cancelled`
  - `Completed` / `Cancelled` -> `[]` (terminal states)
- `Transition(appointment, to, cancelReason)` throws `InvalidOperationException` if invalid, updates `Status`, stamps `ConfirmedAt` / `CheckedInAt` in UTC if null, and sets `CancelReason` (defaulting to `"تم الإلغاء"`).

### 2. `AppointmentService` (`MediCare.Application/Services/AppointmentService.cs`)
- **Dependencies**: `IUnitOfWork`, `IAppointmentStateMachine`, `IRealtimeNotifier`.
- **`GetSlotsAsync(doctorId, date, serviceId)`**:
  1. Calls `ExpireStalePendingAsync` first so expired pending slots are freed immediately.
  2. Verifies doctor exists (`KeyNotFoundException` if not) and checks `TimeOff` for `date` (returns `[]` if on leave).
  3. Loads `WorkingHour` rows for `(int)date.DayOfWeek` ordered by `StartTime`.
  4. Determines `slotDuration` from `Service.Duration` (if `serviceId > 0`) else `Doctor.SlotMinutes` (fallback `15`).
  5. Queries non-cancelled `Appointment`s for that day, then iterates each working shift in `slotDuration` increments, skipping `[BreakStart, BreakEnd)` overlaps and marking `isAvailable = !overlapsBooking && current > DateTime.Now`.
- **`GetSuggestedStartDetailsAsync(doctorId, date, serviceId)`**:
  - Computes the next recommended start time for Reception `QuickBook`. If appointments exist for the day, starts from `latest.StartAt.AddMinutes(latestDuration)` and loops up to 200 iterations to skip overlapping appointments, breaks, and shift gaps.
- **`BookAsync(BookAppointmentDto dto)`**:
  1. Calls `ExpireStalePendingAsync`.
  2. Validates doctor, service, no `TimeOff` on that date, and no overlapping non-cancelled `Appointment` (`dto.StartAt < a.EndAt && a.StartAt < endAt`).
  3. For `BookingSource.Reception` with `PaidAmount`, validates `0 <= PaidAmount <= service.Price`.
  4. Opens a database transaction (`BeginTransactionAsync`):
     - Resolves or creates `Patient` via `ResolvePatientAsync` (matches by `PatientId` or normalized phone + case-insensitive full name; updates vitals/demographics if `Reception`; marks `IsPhoneVerified = true` if `WhatsApp`).
     - If `Source != Reception`, enforces max 2 active future appointments for that phone number.
     - Reads `ClinicSettings` to compute `DepositAmount` (`DepositEnabled && !AutoConfirmReception`) and `DepositStatus`.
     - Sets `Status = Pending` if `ForcePendingWebsiteVerification || DepositStatus == Pending`, else `Confirmed`. Generates `MC-XXXXXX` verification code if `ForcePendingWebsiteVerification`.
     - Creates `Appointment` and `Invoice` (applying `receptionPaidAmount` if provided), saves, and commits transaction.
  5. Notifies SignalR (`NotifyQueueUpdatedAsync`) and returns `AppointmentDto`.
- **`ExpireStalePendingAsync()`**:
  - Reads `ClinicSettings.PendingExpiryMinutes` (default 60), finds all `Pending` appointments with `CreatedAt <= DateTime.UtcNow.AddMinutes(-expiryMinutes)`, transitions each to `Cancelled`, saves, and notifies affected doctor/reception SignalR groups.

### 3. `PendingExpiryHostedService` (`MediCare.Infrastructure/Services/PendingExpiryHostedService.cs`)
- Runs a `PeriodicTimer` every 1 minute, creates a DI scope (`IServiceScopeFactory`), resolves `IAppointmentService`, and invokes `ExpireStalePendingAsync`. Exceptions are caught so the background timer does not crash the host.

### 4. `SchedulesController` (`MediCare.Web/Areas/Admin/Controllers/SchedulesController.cs`)
- `AddWorkingHour`: Validates `EndTime > StartTime` and checks `WorkingHour.Overlaps(candidate)` against existing shifts for that doctor/day.
- `AddVacation`: Checks for non-cancelled appointments in `[FromDate, ToDate]`. If conflicts exist and `!model.ForceCreate`, re-renders `Vacations` view with `ViewBag.Conflicts` so Admin can confirm before saving.

---

## E. Database Explanation

| Table | Key Columns & Constraints | Relationships |
|---|---|---|
| `WorkingHours` | `Id` (PK), `DoctorId` (FK), `DayOfWeek` (int 0–6), `StartTime` (time), `EndTime` (time), `BreakStart` (time?), `BreakEnd` (time?) | N:1 `Doctors` (`Cascade` on delete) |
| `TimeOffs` | `Id` (PK), `DoctorId` (FK), `FromDate` (date), `ToDate` (date), `Reason` (max 500) | N:1 `Doctors` (`Cascade` on delete) |
| `Appointments` | `Id` (PK), `DoctorId` (FK), `PatientId` (FK), `ServiceId` (FK), `StartAt`, `EndAt`, `Status` (int), `Source` (int), `VerificationCode` (max 20, indexed), `DepositAmount` (decimal 18,2), `DepositStatus`, `WaivedByUserId` (FK?), `DepositMethod`, vitals (`BloodPressureSystolic`, `BloodPressureDiastolic`, `BloodSugar` 6,1, `TemperatureC` 4,1), `CreatedAt`. **Unique filtered index** on `(DoctorId, StartAt)` where `[Status] <> 5` (Cancelled). | N:1 `Doctors`, `Patients`, `Services` (`Restrict`); N:1 `AspNetUsers` (`SetNull`); 1:1 `Visit`, `Invoice`; 1:N `WhatsAppMessages` |

---

## F. API & Endpoint Documentation

| HTTP | Route | Purpose | Parameters / Body | Auth | Responses / Errors |
|---|---|---|---|---|---|
| `GET` | `/api/slots` | Get time slots for doctor & date | `doctorId` (req), `date` (`DateOnly`, req), `serviceId` (opt) | Anonymous | `200` JSON array `{ startAt, endAt, label, isAvailable }`, `400`, `404` |
| `GET` | `/clinic/{slug?}` | Public clinic page | `slug` (route, opt) | Anonymous | `200 View` |
| `GET/POST` | `/book` & `/clinic/{slug}/book` | Public booking form & submission | `PublicBookVm` | Anonymous | `302 BookingConfirmation` or `200 View` with errors |
| `GET` | `/booking/confirmation/{id}` | Booking summary + `wa.me` verify link | `id` (route) | Anonymous | `200 View` or `404` |
| `GET` | `/Admin/Schedules/WorkingHours` | Manage doctor working hours | `doctorId` (query, opt) | `Admin` | `200 View` |
| `POST` | `/Admin/Schedules/AddWorkingHour` | Add working shift | `WorkingHourVm` + AntiForgery | `Admin` | `302 WorkingHours` |
| `POST` | `/Admin/Schedules/DeleteWorkingHour` | Delete working shift | `id`, `doctorId` + AntiForgery | `Admin` | `302 WorkingHours` |
| `GET` | `/Admin/Schedules/Vacations` | List doctor vacations | None | `Admin` | `200 View` |
| `POST` | `/Admin/Schedules/AddVacation` | Add vacation (with conflict check) | `TimeOffVm` + AntiForgery | `Admin` | `302 Vacations` or `200 View` with conflicts |
| `POST` | `/Admin/Schedules/DeleteVacation` | Delete vacation | `id` + AntiForgery | `Admin` | `302 Vacations` |
| `GET` | `/Doctor/Dashboard/Index` | Doctor daily queue & calendar | `doctorId`, `date`, `search` | `Doctor,Admin` | `200 View` |
| `GET` | `/Doctor/Dashboard/GetAppointmentDates` | Monthly appointment counts | `doctorId`, `year`, `month` | `Doctor,Admin` | `200 JSON` dictionary `{ "yyyy-MM-dd": count }` |
| `POST` | `/Doctor/Dashboard/StartVisit` | Transition appointment to `InProgress` & open visit | `appointmentId`, `returnDate` | `Doctor,Admin` | `302 /Doctor/Visit/Index` |
| `GET/POST` | `/Doctor/Dashboard/Schedule` & `AddWorkingHour` / `AddTimeOff` | Doctor self-service schedule | Form params | `Doctor,Admin` | `200 View` / `302 Schedule` |
| `GET` | `/Reception/Dashboard/Index` | Reception daily & pending boards | `date`, `doctorId` | `Reception,Admin` | `200 View` |
| `GET` | `/Reception/Dashboard/GetBoardPartial` & `GetPendingBoardPartial` | AJAX HTML board rows | `date`, `doctorId` | `Reception,Admin` | `200 PartialView` |
| `GET` | `/Reception/Dashboard/GetDayCounters` | AJAX board KPIs | `date`, `doctorId` | `Reception,Admin` | `200 JSON` |
| `GET/POST` | `/Reception/Dashboard/QuickBook` | Reception walk-in/phone booking | `QuickBookVm` | `Reception,Admin` | `302 Index` or `200 View` |
| `POST` | `/Reception/Dashboard/ConfirmAppointment` / `CheckIn` / `CancelAppointment` | Lifecycle actions | `appointmentId`, `reason` | `Reception,Admin` | `302 Index` |
| `GET` | `/Reception/Dashboard/GetSlots` & `GetSuggestedStart` | AJAX slot & suggestion helpers | `doctorId`, `date`, `serviceId` | `Reception,Admin` | `200 JSON` |

---

## G. Real Execution Flow

### Scenario: Receptionist Creates a QuickBook Appointment with Immediate Check-In
1. Receptionist opens `GET /Reception/Dashboard/QuickBook`. Controller loads active doctors/services and calls `IAppointmentService.GetSuggestedStartDetailsAsync` to pre-fill `StartAt`.
2. Receptionist fills patient info, vitals, `Amount`, `Method`, and checks `ImmediateCheckIn = true`, then submits `POST /Reception/Dashboard/QuickBook`.
3. `DashboardController.QuickBook` validates `QuickBookVm` using `QuickBookVmValidator` and verifies `0 < Amount <= selectedService.Price` (if price > 0).
4. Controller calls `IAppointmentService.BookAsync` with `Source = BookingSource.Reception` and `AutoConfirmReception = true`.
5. `AppointmentService.BookAsync` checks `TimeOff` and slot conflicts, begins a DB transaction, resolves/creates the `Patient`, creates the `Appointment` (`Status = Confirmed`) and `Invoice` (applying `PaidAmount`), saves, and commits.
6. `BookAsync` calls `_realtimeNotifier.NotifyQueueUpdatedAsync(doctor.Id)`.
7. Because `model.ImmediateCheckIn` is `true`, controller calls `IAppointmentService.CheckInAsync(booked.Id)`, transitioning `Confirmed -> CheckedIn`, stamping `CheckedInAt = DateTime.UtcNow`, saving, and firing `NotifyQueueUpdatedAsync` again.
8. Controller logs `"CreateReceptionVisit"` via `IAuditService` and redirects to `/Reception/Dashboard/Index`.

---

## H. Testing Guide

| Category | Test Case | Expected Result |
|---|---|---|
| **Positive** | `GET /api/slots?doctorId=1&date=2026-12-20` on a working day | Returns `200` with slots matching `WorkingHour` minus `BreakStart..BreakEnd` and existing bookings. |
| **Positive** | Receptionist calls `CheckIn` on a `Confirmed` appointment | Status becomes `CheckedIn`, `CheckedInAt` is populated, `GetQueuePositionAsync` returns `>= 1`. |
| **Negative** | Two concurrent or duplicate bookings for the same `(DoctorId, StartAt)` | Second booking throws `InvalidOperationException` (or SQL unique filtered index violation). |
| **Negative** | `AppointmentStateMachine.Transition` from `Completed` to `CheckedIn` | Throws `InvalidOperationException`. |
| **Negative** | Public Web booking for a phone that already has 2 active future appointments | `BookAsync` throws `"عذراً، الحد الأقصى للحجوزات النشطة هو موعدين فقط لنفس رقم الموبايل."`. |
| **Validation** | `PublicBookVm` submitted with `StartAt` in the past or invalid phone | `PublicBookVmValidator` fails; booking is not created. |
| **Authorization** | Unauthenticated user calls `POST /Reception/Dashboard/CheckIn` | Redirected to `/Account/Login` (302). |
| **Database** | `ExpireStalePendingAsync` runs when a `Pending` appointment has `CreatedAt` older than `PendingExpiryMinutes` | Appointment transitions to `Cancelled` with auto-expiry reason. |
