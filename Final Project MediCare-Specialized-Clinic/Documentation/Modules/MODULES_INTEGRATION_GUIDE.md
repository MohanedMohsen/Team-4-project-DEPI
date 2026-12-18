# MediCare – Modules Integration Guide

## 1. Architecture Overview

MediCare follows a **4-layer Clean/Onion Architecture** (`MediCare.Domain`, `MediCare.Application`, `MediCare.Infrastructure`, `MediCare.Web`), divided logically into **5 Backend Modules**:

- **Module 1**: Identity, Clinic Administration & Governance
- **Module 2**: Scheduling, Appointments & Queue Management
- **Module 3**: Clinical Visits, Prescriptions & Drug Catalog
- **Module 4**: Patient CRM & Billing / Payments
- **Module 5**: Omnichannel Communication & Real-Time Collaboration

```mermaid
flowchart TD
    subgraph M1["Module 1: Identity & Governance"]
        Auth["AccountController / Identity"]
        Admin["Users / Services / Settings / AuditLogs"]
        AuditSvc["IAuditService / IEmailSender"]
    end

    subgraph M2["Module 2: Scheduling & Queue"]
        ApptSvc["IAppointmentService / StateMachine"]
        Sched["Schedules / PublicClinic / SlotsApi"]
        Expiry["PendingExpiryHostedService"]
    end

    subgraph M3["Module 3: Clinical & Drugs"]
        VisitSvc["IVisitService"]
        VisitCtrl["VisitController / DrugsApi"]
        PdfSvc["IPrescriptionPdfService (QuestPDF)"]
    end

    subgraph M4["Module 4: Patient CRM & Billing"]
        BillSvc["IBillingService"]
        PatientCRM["Patient Lookup / Profile / PhoneNormalizer"]
        InvoiceDomain["Invoice.ApplyPayment"]
    end

    subgraph M5["Module 5: Omnichannel & Real-Time"]
        Bot["IBotFlowEngine / WhatsAppWebhook"]
        WA["IWhatsAppService (Cloud / Mock)"]
        Chat["IStaffChatService / StaffChatController"]
        SignalR["IRealtimeNotifier / ReceptionHub"]
    end

    %% Dependencies
    M2 -->|"Audit & ClinicSettings / Service / Doctor"| M1
    M2 -->|"ResolvePatient / Invoice creation"| M4
    M2 -->|"NotifyQueueUpdatedAsync"| SignalR

    M3 -->|"StartVisit / CompleteVisit / Cancel"| M2
    M3 -->|"Audit & ClinicSettings"| M1
    M3 -->|"SendDocumentAsync (Rx PDF)"| WA

    M4 -->|"IAppointmentStateMachine (Confirm on deposit)"| M2
    M4 -->|"NotifyQueueUpdatedAsync"| SignalR
    M4 -->|"Audit"| M1

    M5 -->|"Book / Cancel / VerifyCode / QueuePos"| M2
    M5 -->|"PhoneNormalizer"| M4
    M5 -->|"ApplicationUser / ClinicSettings"| M1
```

---

## 2. How the Five Modules Communicate

All cross-module communication happens **in-process via Dependency Injection (DI)** using **Application/Domain interfaces** and **shared EF Core persistence (`IUnitOfWork`)**:

1. **Module 1 -> All Modules**:
   - Provides authenticated `ClaimsPrincipal` (`UserManager<ApplicationUser>`, `[Authorize(Roles = ...)]`).
   - Provides `IAuditService.LogAsync(...)` called by Modules 1, 2, 3, and 4 after sensitive mutations.
   - Provides `ClinicSettings` (deposit %, pending expiry minutes, clinic address, payment instructions) and `Service` / `Doctor` lookup data.
2. **Module 2 <-> Module 4**:
   - During `AppointmentService.BookAsync` (Module 2), it calls `ResolvePatientAsync` to match/create a `Patient` (Module 4) and creates an initial `Invoice` (Module 4) atomically inside the same `IUnitOfWork` transaction.
   - During `BillingService.RecordPaymentAsync` (Module 4), if payment satisfies a pending deposit, Module 4 calls `IAppointmentStateMachine.Transition` (Module 2) to transition the `Appointment` from `Pending` to `Confirmed`.
   - Both modules call `IRealtimeNotifier.NotifyQueueUpdatedAsync(doctorId)` (Module 5).
3. **Module 3 -> Modules 1, 2, 5**:
   - `VisitController` (Module 3) calls `IAppointmentService.StartVisitAsync`, `CompleteVisitAsync`, and `CancelAsync` (Module 2).
   - `VisitController.FinishVisit` generates a PDF via `IPrescriptionPdfService` (Module 3) and sends it via `IWhatsAppService.SendDocumentAsync` (Module 5), then logs via `IAuditService` (Module 1).
4. **Module 5 -> Modules 1, 2, 4**:
   - `BotFlowEngine` (Module 5) calls `IAppointmentService` (`GetAvailableDaysAsync`, `GetSlotsAsync`, `BookAsync`, `ConfirmByVerificationCodeAsync`, `CancelAsync`, `GetQueuePositionAsync`) (Module 2).
   - `BotFlowEngine` and `WhatsAppCloudService` / `MockWhatsAppService` use `PhoneNormalizer` (Module 4) and read `ClinicSettings` (Module 1).
   - `StaffChatService` (Module 5) reads `ApplicationUser` (Module 1) and formats timestamps with `ArabicTimeFormatter` (Module 5).

---

## 3. Shared Interfaces & Entities

### Shared Interfaces
| Interface | Defined In | Implemented By | Consumed By |
|---|---|---|---|
| `IUnitOfWork` & `IRepository<T>` | `MediCare.Domain` | `MediCare.Infrastructure` (Shared Core) | All 5 Modules |
| `IAuditService` | `MediCare.Application` | Module 1 (`AuditService`) | Modules 1, 2, 3, 4 |
| `IAppointmentService` | `MediCare.Application` | Module 2 (`AppointmentService`) | Modules 2, 3, 4, 5 |
| `IAppointmentStateMachine` | `MediCare.Domain` | Module 2 (`AppointmentStateMachine`) | Modules 2, 4 |
| `IBillingService` | `MediCare.Application` | Module 4 (`BillingService`) | Module 4 (`Reception/DashboardController`) |
| `IVisitService` | `MediCare.Application` | Module 3 (`VisitService`) | Module 3 |
| `IPrescriptionPdfService` | `MediCare.Domain` | Module 3 (`QuestPdfService`) | Module 3, Reception (`DownloadPrescription`) |
| `IRealtimeNotifier` | `MediCare.Application` | Module 5 (`SignalRRealtimeNotifier` / `NullRealtimeNotifier`) | Modules 2, 4, 5 |
| `IWhatsAppService` | `MediCare.Domain` | Module 5 (`WhatsAppCloudService` / `MockWhatsAppService`) | Modules 3, 5 |
| `IBotFlowEngine` | `MediCare.Application` | Module 5 (`BotFlowEngine`) | Module 5 |
| `IStaffChatService` | `MediCare.Application` | Module 5 (`StaffChatService`) | Module 5 |
| `IEmailSender` | `MediCare.Domain` | Module 1 (`SendGridEmailService`) | Module 1 |

### Shared Entities
- **`Appointment` (Owned by Module 2)**: Read/referenced by Module 3 (`Visit.AppointmentId`), Module 4 (`Invoice.AppointmentId`), and Module 5 (`WhatsAppMessage.RelatedAppointmentId`).
- **`Patient` (Owned by Module 4)**: Referenced by Module 2 (`Appointment.PatientId`), Module 3 (`Visit.PatientId`, `Prescription.PatientId`), and Module 4 (`Invoice.PatientId`).
- **`Doctor` & `Service` & `ClinicSettings` & `ApplicationUser` (Owned by Module 1)**: Read by all modules for display, scheduling, PDF headers, and authorization.

---

## 4. Avoiding Circular Dependencies

1. **Project-Level Dependency Direction**:
   - `MediCare.Web` -> `MediCare.Application` & `MediCare.Infrastructure`
   - `MediCare.Infrastructure` -> `MediCare.Application` & `MediCare.Domain`
   - `MediCare.Application` -> `MediCare.Domain`
   - `MediCare.Domain` -> *(no project dependencies)*
2. **Service-Level Dependency Direction (Acyclic)**:
   - `AppointmentService` (M2) -> `IAppointmentStateMachine` (M2), `IRealtimeNotifier` (M5)
   - `BillingService` (M4) -> `IAppointmentStateMachine` (M2), `IRealtimeNotifier` (M5)
   - `VisitService` (M3) -> `IUnitOfWork` only (no dependency on M2/M4/M5 services!)
   - `BotFlowEngine` (M5) -> `IAppointmentService` (M2), `IWhatsAppService` (M5)
   - **Rule**: `AppointmentService` (M2) MUST NOT inject `IBotFlowEngine` (M5) or `IBillingService` (M4), and `BillingService` (M4) MUST NOT inject `IAppointmentService` (M2), because `AppointmentService` already notifies `IRealtimeNotifier` and `BillingService` only needs `IAppointmentStateMachine`.

---

## 5. Files That Must NOT Be Modified Independently by Multiple Developers

The following files are **shared integration points** or **composite files**. Changes to them must be coordinated via pull requests and approved by the team lead / co-owners:

1. **Solution & DI Wiring**:
   - `MediCare.Web/Program.cs`
   - `MediCare.Application/DependencyInjection.cs`
   - `MediCare.Infrastructure/DependencyInjection.cs`
2. **Persistence & Migrations**:
   - `MediCare.Infrastructure/Persistence/ApplicationDbContext.cs`
   - `MediCare.Infrastructure/Persistence/Repositories/Repository.cs` & `UnitOfWork.cs`
   - `MediCare.Infrastructure/Persistence/Seeders/IdentitySeeder.cs`
   - `MediCare.Infrastructure/Migrations/*` (Never generate overlapping EF Core migrations simultaneously!)
3. **Shared Contracts & DTOs**:
   - `MediCare.Application/Interfaces/ServiceInterfaces.cs`
   - `MediCare.Application/DTOs/AppointmentDtos.cs` (shared between M2, M4, M5)
   - `MediCare.Application/Validators/MedicalAndBillingValidators.cs` (shared between M3 and M4)
   - `MediCare.Infrastructure/Persistence/Configurations/IdentityAndPeopleConfiguration.cs` (shared between M1 and M4)
   - `MediCare.Infrastructure/Persistence/Configurations/WhatsAppAndSystemConfiguration.cs` (shared between M1 and M5)
4. **Composite UI Controllers (Contain actions from multiple modules)**:
   - `MediCare.Web/Areas/Reception/Controllers/DashboardController.cs` (M2 booking/board + M4 patient/billing + M3 `DownloadPrescription`)
   - `MediCare.Web/Areas/Doctor/Controllers/DashboardController.cs` (M2 queue/schedule + M4 read-only `Patients`/`PatientDetails`)

---

## 6. Integration Workflow for Developers

1. **Branching**: Each developer works on `feature/module-0X-<task>` branched from `main`.
2. **Contract-First**: If a developer needs a new method on a shared interface (e.g., `IAppointmentService`), agree on the signature in `ServiceInterfaces.cs` first, merge the interface/stub, and then implement.
3. **Migrations**: Only one developer at a time should run `dotnet ef migrations add` after pulling the latest `main`.
4. **Local Testing**: Keep `WhatsApp:Enabled` as `false` in `appsettings.Development.json` so `MockWhatsAppService` is used safely without external Meta API calls.
