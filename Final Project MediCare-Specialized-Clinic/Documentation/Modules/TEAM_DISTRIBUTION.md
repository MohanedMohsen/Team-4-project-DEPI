# MediCare – Team Distribution & Ownership Plan

This document assigns the 5 Backend modules to 5 .NET developers so each owns a distinct domain boundary with balanced complexity and minimal merge conflicts.

---

## Summary Table

| Developer | Assigned Module | Primary Domain Focus | Estimated Complexity |
|---|---|---|---|
| **Developer 1** | Module 1: Identity, Clinic Administration & Governance | Auth, Users, Roles, Services, Settings, Audit, Email | Medium |
| **Developer 2** | Module 2: Scheduling, Appointments & Queue Management | Slots, Booking, State Machine, Queue, Expiry Job | High (Core) |
| **Developer 3** | Module 3: Clinical Visits, Prescriptions & Drug Catalog | Visits, Prescriptions, Drug Search, QuestPDF, QR | High |
| **Developer 4** | Module 4: Patient CRM & Billing / Payments | Patient Master, Phone Normalization, Invoices, Payments | Medium-High |
| **Developer 5** | Module 5: Omnichannel Communication & Real-Time | WhatsApp Webhook, Bot Engine, Staff Chat, SignalR | High |

---

## Developer 1 → Module 1: Identity, Clinic Administration & Governance

### Owned Files & Folders
- **Domain**: `Constants/AppRoles.cs`, `Entities/ApplicationUser.cs`, `Entities/ApplicationRole.cs`, `Entities/Doctor.cs`, `Entities/Receptionist.cs`, `Entities/Service.cs`, `Entities/ClinicSettings.cs`, `Entities/AuditLog.cs`, `Interfaces/IEmailSender.cs`
- **Application**: `Services/AuditService.cs`
- **Infrastructure**: `Services/SendGridEmailService.cs`, `Persistence/Seeders/IdentitySeeder.cs`
- **Web**:
  - `Controllers/AccountController.cs`, `Controllers/HomeController.cs`
  - `Areas/Admin/Controllers/DashboardController.cs`, `UsersController.cs`, `ServicesController.cs`, `SettingsController.cs`, `AuditLogsController.cs`
  - `Models/AuthViewModels.cs`, `Areas/Admin/Models/AdminViewModels.cs` (except `WorkingHourVm`/`TimeOffVm`)
  - `ViewComponents/ClinicBrandViewComponent.cs`

### Responsibilities & Tasks
- Maintain ASP.NET Core Identity, cookie settings, password reset, and role-based redirects.
- Maintain staff provisioning (`Doctor` / `Receptionist`), doctor image/template uploads, and `IsActive` toggling.
- Maintain `ClinicSettings` (deposit %, pending expiry, payment instructions, slug) and `Service` catalog.
- Maintain `IAuditService` and Admin audit log viewer.

### Dependencies & Integration
- **Depended on by**: All modules (for Auth, `ClinicSettings`, `Doctor`, `Service`, `IAuditService`).
- **Depends on**: `PhoneNormalizer` (Module 4) for normalizing staff phone numbers in `AccountController` and `UsersController`.
- **Deliverables**: Reliable auth/RBAC, Admin CRUD, SendGrid/mock email, and audit logging.

---

## Developer 2 → Module 2: Scheduling, Appointments & Queue Management

### Owned Files & Folders
- **Domain**: `Entities/Appointment.cs`, `Entities/WorkingHour.cs`, `Entities/TimeOff.cs`, `Enums/AppointmentStatus.cs`, `Enums/BookingSource.cs`, `Interfaces/IAppointmentStateMachine.cs`
- **Application**: `StateMachine/AppointmentStateMachine.cs`, `Services/AppointmentService.cs`, `Validators/SchedulingValidators.cs`, `DTOs/AppointmentDtos.cs` (scheduling DTOs)
- **Infrastructure**: `Persistence/Configurations/SchedulingAndQueueConfiguration.cs`, `Services/PendingExpiryHostedService.cs`
- **Web**:
  - `Controllers/PublicClinicController.cs`, `Controllers/Api/SlotsApiController.cs`, `Models/PublicClinicViewModels.cs`
  - `Areas/Admin/Controllers/SchedulesController.cs` (`WorkingHourVm`, `TimeOffVm`)
  - `Areas/Doctor/Controllers/DashboardController.cs` (queue, calendar, schedule, `StartVisit`)
  - `Areas/Reception/Controllers/DashboardController.cs` (primary co-owner for `Index`, `GetBoardPartial`, `GetPendingBoardPartial`, `GetDayCounters`, `ConfirmAppointment`, `CheckIn`, `CancelAppointment`, `QuickBook`, `GetSlots`, `GetSuggestedStart`)

### Responsibilities & Tasks
- Maintain slot generation, `GetSuggestedStartDetailsAsync`, and `GetAvailableDaysAsync`.
- Maintain `BookAsync` transactional booking, conflict detection, and max-2 active booking rule.
- Maintain `AppointmentStateMachine` and `PendingExpiryHostedService`.
- Maintain Reception board, Doctor queue, Admin schedules, and Public booking portal.

### Dependencies & Integration
- **Depends on**: Module 1 (`Doctor`, `Service`, `ClinicSettings`), Module 4 (`Patient`, `Invoice`, `PhoneNormalizer`), Module 5 (`IRealtimeNotifier`).
- **Depended on by**: Module 3 (`StartVisitAsync`, `CompleteVisitAsync`, `CancelAsync`), Module 5 (`BotFlowEngine`).
- **Deliverables**: Conflict-free booking, accurate FIFO queue, and automated pending expiry.

---

## Developer 3 → Module 3: Clinical Visits, Prescriptions & Drug Catalog

### Owned Files & Folders
- **Domain**: `Entities/Visit.cs`, `Entities/Attachment.cs`, `Entities/Prescription.cs`, `Entities/PrescriptionItem.cs`, `Entities/DrugBrand.cs`, `Entities/DosageForm.cs`, `Entities/Drug.cs`, `Enums/AttachmentKind.cs`, `Interfaces/IPrescriptionPdfService.cs`
- **Application**: `Services/VisitService.cs`, `DTOs/MedicalAndDrugDtos.cs`, `Validators/MedicalAndBillingValidators.cs` (visit/prescription/drug validators)
- **Infrastructure**: `Persistence/Configurations/MedicalAndDrugsConfiguration.cs`, `Services/QuestPdfService.cs`
- **Web**:
  - `Areas/Doctor/Controllers/VisitController.cs`
  - `Controllers/Api/DrugsApiController.cs`
  - `Areas/Doctor/Models/DoctorViewModels.cs` (`VisitWorkspaceVm`, `SavePrescriptionFormVm`, `FinishVisitFormVm`)
  - `DownloadPrescription` action in `Areas/Reception/Controllers/DashboardController.cs`

### Responsibilities & Tasks
- Maintain `Visit` workspace, diagnosis/notes/voice note saving, and `Attachment` uploads.
- Maintain `Prescription` creation, `DrugBrand.UsageCount` ranking, and `QuickAddCustomDrugAsync`.
- Maintain `QuestPdfService` (RTL A4 layout, doctor custom template margins, QR code generation).
- Maintain `/api/drugs/*` REST endpoints and `VisitController` AJAX endpoints.

### Dependencies & Integration
- **Depends on**: Module 2 (`IAppointmentService`), Module 1 (`ClinicSettings`, `Doctor`, `IAuditService`), Module 5 (`IWhatsAppService.SendDocumentAsync`).
- **Deliverables**: Complete EMR visit flow, fast drug search, and pixel-accurate Arabic PDF prescriptions.

---

## Developer 4 → Module 4: Patient CRM & Billing / Payments

### Owned Files & Folders
- **Domain**: `Entities/Patient.cs`, `Entities/Invoice.cs`, `Enums/InvoiceStatus.cs`, `Enums/DepositStatus.cs`, `Enums/PaymentMethod.cs`
- **Application**: `Services/BillingService.cs`, `Common/PhoneNormalizer.cs`, `Validators/MedicalAndBillingValidators.cs` (`RecordPaymentDtoValidator`), `DTOs/AppointmentDtos.cs` (`RecordPaymentDto`)
- **Infrastructure**: `Persistence/Configurations/BillingConfiguration.cs`, `Patient` section of `IdentityAndPeopleConfiguration.cs`
- **Web**:
  - `Areas/Reception/Controllers/DashboardController.cs` (co-owner for `ConfirmDeposit`, `WaiveDeposit`, `RecordPayment`, `LookupPatientByPhone`, `SearchPatients`, `Patients`, `PatientDetails`, `UpdatePatient`)
  - `Areas/Reception/Models/ReceptionViewModels.cs` (`EditPatientVm`)
  - `Patients` & `PatientDetails` actions in `Areas/Doctor/Controllers/DashboardController.cs`

### Responsibilities & Tasks
- Maintain `Patient` master records, `PhoneNormalizer`, phone verification propagation, and guardian/dependent relations.
- Maintain `BillingService` (`GetOrCreateAppointmentInvoiceAsync`, `RecordPaymentAsync`, `GetTodayCollectedAsync`) and `Invoice.ApplyPayment`.
- Maintain Reception patient search/directory/profile and deposit/payment collection flows.

### Dependencies & Integration
- **Depends on**: Module 2 (`IAppointmentStateMachine`, `IAppointmentService` for deposit confirm/waive), Module 5 (`IRealtimeNotifier`), Module 1 (`IAuditService`).
- **Depended on by**: Module 2 (`ResolvePatientAsync`, `Invoice` creation), Module 1 & 5 (`PhoneNormalizer`).
- **Deliverables**: Accurate financial accounting, zero-overpayment enforcement, and clean patient deduplication.

---

## Developer 5 → Module 5: Omnichannel Communication & Real-Time Collaboration

### Owned Files & Folders
- **Domain**: `Entities/WhatsAppConversation.cs`, `Entities/WhatsAppMessage.cs`, `Entities/ChatMessage.cs`, `Entities/ChatReadState.cs`, `Enums/ConversationState.cs`, `Enums/DeliveryStatus.cs`, `Enums/MessageDirection.cs`, `Enums/MsgType.cs`, `Interfaces/IWhatsAppService.cs`
- **Application**: `Services/BotFlowEngine.cs`, `Services/StaffChatService.cs`, `Common/ArabicTimeFormatter.cs`, `DTOs/StaffChatDtos.cs`, `Validators/StaffChatValidators.cs`, `DTOs/AppointmentDtos.cs` (`BotIncomingMessageDto`, `BotReplyDto`)
- **Infrastructure**: `Services/WhatsAppCloudService.cs`, `Services/MockWhatsAppService.cs`, `Services/NullRealtimeNotifier.cs`, WhatsApp/Chat sections of `WhatsAppAndSystemConfiguration.cs`
- **Web**:
  - `Controllers/Api/WhatsAppWebhookController.cs`
  - `Controllers/StaffChatController.cs`
  - `Hubs/ReceptionHub.cs`
  - `Services/SignalRRealtimeNotifier.cs`

### Responsibilities & Tasks
- Maintain Meta WhatsApp Cloud API webhook verification, payload parsing, status updates, and `WaMessageId` deduplication.
- Maintain `BotFlowEngine` conversational booking, verification code (`MC-XXXXXX`), queue lookup, and cancellation flows.
- Maintain 24-hour session window enforcement in `WhatsAppCloudService` and `MockWhatsAppService`.
- Maintain `StaffChatService`, `StaffChatController`, `ReceptionHub`, and `SignalRRealtimeNotifier`.

### Dependencies & Integration
- **Depends on**: Module 2 (`IAppointmentService`), Module 1 (`ApplicationUser`, `ClinicSettings`), Module 4 (`PhoneNormalizer`).
- **Depended on by**: Modules 2, 3, 4 (via `IRealtimeNotifier` and `IWhatsAppService`).
- **Deliverables**: Reliable WhatsApp bot & webhook, real-time SignalR board updates, and staff chat.
