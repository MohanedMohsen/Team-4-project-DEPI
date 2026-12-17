# MediCare – Database Documentation (`MediCareDB`)

**Provider**: Microsoft SQL Server (`Microsoft.EntityFrameworkCore.SqlServer` `8.0.11`).  
**DbContext**: `MediCare.Infrastructure.Persistence.ApplicationDbContext` (extends `IdentityDbContext<ApplicationUser, ApplicationRole, string>`).

---

## 1. Identity Tables (7 Standard ASP.NET Core Identity Tables)
- `AspNetRoles`, `AspNetUsers`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`.
- **`ApplicationUser` Extensions on `AspNetUsers`**:
  - `FullName` (`nvarchar(200)`, NOT NULL)
  - `PreferredLanguage` (`nvarchar(10)`, NOT NULL, default `"ar"`)
  - `IsActive` (`bit`, NOT NULL)
  - `CreatedAt` (`datetime2`, NOT NULL)

---

## 2. Domain & System Tables

### `Doctors`
| Column | Type | Constraints / Notes |
|---|---|---|
| `Id` | `int` | PK, Identity |
| `UserId` | `nvarchar(450)` | FK → `AspNetUsers.Id` (1:1, `Restrict`) |
| `Specialty` | `nvarchar(150)` | NOT NULL |
| `Bio` | `nvarchar(2000)` | |
| `AvgConsultMinutes` | `int` | Default `15` |
| `SlotMinutes` | `int` | Default `15` |
| `WhatsAppPhone` | `nvarchar(20)` | |
| `IsPublic` | `bit` | Default `true` |
| `SignaturePath` | `nvarchar(500)` | Nullable |
| `PrescriptionTemplatePath` | `nvarchar(500)` | Nullable |
| `TemplateTopMm` / `TemplateBottomMm` / `TemplateSideMm` | `int` | Defaults `40`, `35`, `15` |
| `TemplateHasSignature` | `bit` | Default `false` |

### `Receptionists`
- `Id` (`int`, PK), `UserId` (`nvarchar(450)`, FK → `AspNetUsers.Id`, 1:1, `Restrict`), `HireDate` (`date`).

### `Patients`
- `Id` (`int`, PK), `Phone` (`nvarchar(20)`, NOT NULL, **Indexed**), `IsPhoneVerified` (`bit`), `FullName` (`nvarchar(200)`, NOT NULL), `Age` (`int?`), `Gender` (`nvarchar(20)?`), `BloodType` (`nvarchar(10)?`), `Allergies` (`nvarchar(1000)?`), `ChronicConditions` (`nvarchar(1000)?`), `GuardianPatientId` (`int?`, self-FK → `Patients.Id`, `Restrict`).
- *Note*: Multiple `Patient` rows may share the same `Phone` (e.g., family members) distinguished by `(Phone, FullName)`.

### `Services`
- `Id` (`int`, PK), `Name` (`nvarchar(200)`, NOT NULL), `Duration` (`int`, default `15`), `Price` (`decimal(18,2)`), `IsActive` (`bit`).

### `WorkingHours`
- `Id` (`int`, PK), `DoctorId` (`int`, FK → `Doctors.Id`, `Cascade`), `DayOfWeek` (`int`, `0..6`), `StartTime` (`time`), `EndTime` (`time`), `BreakStart` (`time?`), `BreakEnd` (`time?`).

### `TimeOffs`
- `Id` (`int`, PK), `DoctorId` (`int`, FK → `Doctors.Id`, `Cascade`), `FromDate` (`date`), `ToDate` (`date`), `Reason` (`nvarchar(500)`).

### `Appointments`
| Column | Type | Constraints / Notes |
|---|---|---|
| `Id` | `int` | PK |
| `DoctorId` | `int` | FK → `Doctors.Id` (`Restrict`) |
| `PatientId` | `int` | FK → `Patients.Id` (`Restrict`) |
| `ServiceId` | `int` | FK → `Services.Id` (`Restrict`) |
| `StartAt`, `EndAt` | `datetime2` | Unique filtered index `(DoctorId, StartAt)` WHERE `[Status] <> 5` (Cancelled) |
| `Status` | `int` (`AppointmentStatus`) | `0=Pending, 1=Confirmed, 2=CheckedIn, 3=InProgress, 4=Completed, 5=Cancelled` |
| `Source` | `int` (`BookingSource`) | `0=Web, 1=WhatsApp, 2=Reception` |
| `ConfirmedAt`, `CheckedInAt`, `CreatedAt` | `datetime2` | `ConfirmedAt` & `CheckedInAt` nullable |
| `CancelReason` | `nvarchar(500)` | Nullable |
| `VerificationCode` | `nvarchar(20)` | Nullable, **Indexed** (`MC-XXXXXX`) |
| `DepositAmount` | `decimal(18,2)` | |
| `DepositStatus` | `int` (`DepositStatus`) | `0=NotRequired, 1=Pending, 2=Paid, 3=Waived` |
| `WaivedByUserId` | `nvarchar(450)` | Nullable FK → `AspNetUsers.Id` (`SetNull`) |
| `DepositMethod` | `int?` (`PaymentMethod`) | Nullable |
| `BloodPressureSystolic`, `BloodPressureDiastolic` | `int?` | Per-visit vitals |
| `BloodSugar` | `decimal(6,1)?` | Per-visit vitals |
| `TemperatureC` | `decimal(4,1)?` | Per-visit vitals |

### `Invoices`
- `Id` (`int`, PK), `AppointmentId` (`int`, **Unique** FK → `Appointments.Id`, `Restrict`), `PatientId` (`int`, FK → `Patients.Id`, `Restrict`), `Total`, `Paid`, `Remaining` (`decimal(18,2)`), `Method` (`int?`), `Status` (`int`: `0=Unpaid, 1=Partial, 2=Paid`), `IssuedAt` (`datetime2`), `PaidAt` (`datetime2?`), `Note` (`nvarchar(500)?`).

### `Visits`, `Attachments`, `Prescriptions`, `PrescriptionItems`
- **`Visits`**: `Id` (PK), `PatientId` (FK `Restrict`), `DoctorId` (FK `Restrict`), `AppointmentId` (**Unique** FK `Restrict`), `Diagnosis` (`nvarchar(max)?`), `Notes` (`nvarchar(max)?`), `VoiceNotePath` (`nvarchar(1000)?`), `CreatedAt` (`datetime2`).
- **`Attachments`**: `Id` (PK), `VisitId` (FK `Cascade`), `FileName` (`nvarchar(255)`), `BlobUrl` (`nvarchar(1000)`), `Kind` (`int`: `Lab/Xray/Report`).
- **`Prescriptions`**: `Id` (PK), `VisitId` (FK `Restrict`), `DoctorId` (FK `Restrict`), `PatientId` (FK `Restrict`), `IssuedAt` (`datetime2`), `Notes` (`nvarchar(2000)?`).
- **`PrescriptionItems`**: `Id` (PK), `PrescriptionId` (FK `Cascade`), `DrugId` (FK → `Drugs.Id`, `Restrict`), `Dose` (`nvarchar(200)`), `Frequency` (`nvarchar(200)`), `DurationDays` (`int`), `Instructions` (`nvarchar(500)`).

### `DosageForms`, `DrugBrands`, `Drugs`
- **`DosageForms`**: `Id` (PK), `NameEn` (`nvarchar(50)`), `NameAr` (`nvarchar(50)`).
- **`DrugBrands`**: `Id` (PK), `NameEn` (`nvarchar(250)`), `NameAr` (`nvarchar(250)?`), `SearchNameAr` (`nvarchar(250)?`), `ActiveIngredient`, `Company` (`nvarchar(500)?`), `Description` (`nvarchar(500)?`), `Uses`, `UsageCount` (`int`).
- **`Drugs`**: `Id` (PK, `ValueGeneratedNever()`), `BrandId` (FK `Restrict`), `DosageFormId` (FK `Restrict`), `Concentration` (`nvarchar(150)?`), `FullNameEn` (`nvarchar(500)`), `FullNameAr` (`nvarchar(500)?`), `Barcode` (`nvarchar(100)?`), `Price` (`nvarchar(50)?`), `IsCustom` (`bit`), `DoctorId` (`int?`, FK `SetNull`).

### `WhatsAppConversations`, `WhatsAppMessages`
- **`WhatsAppConversations`**: `Id` (PK), `Phone` (`nvarchar(20)`, **Unique**), `State` (`int`), `ContextJson` (`nvarchar(max)`), `LastInboundAt` (`datetime2`), `WindowExpiresAt` (`datetime2`).
- **`WhatsAppMessages`**: `Id` (PK), `ConversationId` (FK `Cascade`), `WaMessageId` (`nvarchar(150)`, **Unique**), `Direction` (`int`), `Type` (`int`), `Body`, `MediaUrl` (`nvarchar(1000)?`), `Status` (`int`), `RelatedAppointmentId` (`int?`, FK `SetNull`), `CreatedAt` (`datetime2`).

### `ClinicSettings`, `AuditLogs`, `ChatMessages`, `ChatReadStates`
- **`ClinicSettings`**: Single configuration row (`ClinicName`, `Address`, `Phone`, `WhatsAppPhoneNumberId`, `DepositEnabled`, `DepositPercent`, payment instructions, `CancelWindowHours`, `PendingExpiryMinutes`, `PublicSlug` **Unique**, `SeoTitle`).
- **`AuditLogs`**: `Id` (PK), `UserId` (FK `SetNull`), `Action` (`nvarchar(100)`), `Entity` (`nvarchar(100)`), `EntityId` (`nvarchar(100)`), `OldJson`, `NewJson`, `At` (`datetime2`).
- **`ChatMessages`**: `Id` (PK), `SenderUserId` (FK `Restrict`), `Body` (`nvarchar(1000)`), `SentAt` (`datetime2`, **Indexed**).
- **`ChatReadStates`**: `UserId` (PK, FK → `AspNetUsers.Id`, `Cascade`), `LastReadMessageId` (`int`), `LastReadAt` (`datetime2`).

---

## 3. Main Data Flows
1. **Booking Flow (`AppointmentService.BookAsync`)**: Inside a DB transaction, resolves/creates `Patient` by `(Phone, FullName)`, inserts `Appointment` (`Pending` or `Confirmed`) and `Invoice` (`Unpaid`, `Partial`, or `Paid` for Reception), then broadcasts `QueueUpdated`.
2. **Consultation Flow (`VisitController.FinishVisit`)**: Upserts `Visit` (`Diagnosis`, `Notes`), inserts `Prescription` + `PrescriptionItems`, increments `DrugBrand.UsageCount`, transitions `Appointment` → `Completed`, renders PDF on demand, and optionally sends via WhatsApp if `WhatsAppConversation.IsWindowOpen()`.
3. **Pending Expiry (`PendingExpiryHostedService`)**: Every 1 minute, cancels `Pending` appointments where `CreatedAt <= UtcNow - PendingExpiryMinutes`.
