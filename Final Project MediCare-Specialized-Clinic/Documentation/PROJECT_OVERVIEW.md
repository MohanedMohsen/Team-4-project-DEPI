# MediCare – Project Overview & System Architecture

## 1. Executive Summary
**MediCare** is an Arabic Right-to-Left (RTL) medical clinic management and online appointment booking web application built on **.NET 8 (ASP.NET Core MVC)**. It allows unauthenticated patients to browse doctors and services and book appointments online or through a WhatsApp Cloud API bot, while clinic staff (**Admin**, **Doctor**, and **Reception**) manage daily queues, check-ins, deposits/billing, consultations, electronic prescriptions (A4 PDF with QR verification), internal staff chat, and clinic configuration.

---

## 2. Solution & Project Structure

The solution (`MediCare.sln`) follows a **4-project Clean / Onion-style layered architecture**:

```text
MediCare.sln
├── MediCare.Domain          (Core entities, enums, constants, domain interfaces)
├── MediCare.Application     (Business services, state machine, DTOs, validators, formatters)
├── MediCare.Infrastructure  (EF Core DbContext, SQL Server, Identity, PDF/QR, Email, WhatsApp, Seeder)
└── MediCare.Web             (ASP.NET Core MVC, Areas [Admin/Doctor/Reception], API, SignalR Hub, Views)
```

### Project Dependencies & NuGet Packages
| Project | Target | Project References | Key NuGet Packages |
|---|---|---|---|
| `MediCare.Domain` | `net8.0` | None | `Microsoft.Extensions.Identity.Stores` (`8.0.11`) |
| `MediCare.Application` | `net8.0` | `MediCare.Domain` | `FluentValidation` (`11.11.0`), `FluentValidation.DependencyInjectionExtensions` (`11.11.0`), `Microsoft.EntityFrameworkCore` (`8.0.11`) |
| `MediCare.Infrastructure` | `net8.0` | `MediCare.Application`, `MediCare.Domain` | `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (`8.0.11`), `Microsoft.EntityFrameworkCore.SqlServer` (`8.0.11`), `Microsoft.EntityFrameworkCore.Design` (`8.0.11`), `Microsoft.EntityFrameworkCore.Tools` (`8.0.11`), `QuestPDF` (`2024.12.2`), `QRCoder` (`1.6.0`), `ClosedXML` (`0.104.2`) |
| `MediCare.Web` | `net8.0` | `MediCare.Application`, `MediCare.Infrastructure` | `Microsoft.AspNetCore.Identity.UI` (`8.0.11`), `Microsoft.EntityFrameworkCore.Design` (`8.0.11`) |

---

## 3. Architecture & Design Patterns

### Architectural Patterns Used
1. **Layered (Clean/Onion-Inspired) Architecture**:
   - **Domain Layer (`MediCare.Domain`)**: Pure domain models, enums, role constants (`AppRoles`), and abstractions (`IRepository<T>`, `IUnitOfWork`, `IAppointmentStateMachine`, `IPrescriptionPdfService`, `IWhatsAppService`, `IEmailSender`). Has no dependency on EF Core or ASP.NET Core MVC.
   - **Application Layer (`MediCare.Application`)**: Orchestrates business rules via service interfaces (`IAppointmentService`, `IBillingService`, `IVisitService`, `IBotFlowEngine`, `IStaffChatService`, `IAuditService`, `IRealtimeNotifier`), `AppointmentStateMachine`, DTOs, FluentValidation validators, `PhoneNormalizer`, and `ArabicTimeFormatter`.
   - **Infrastructure Layer (`MediCare.Infrastructure`)**: Implements persistence (`ApplicationDbContext`, `Repository<T>`, `UnitOfWork`, Fluent API `IEntityTypeConfiguration` classes, EF Core migrations, `IdentitySeeder`) and external/platform services (`QuestPdfService`, `WhatsAppCloudService`, `MockWhatsAppService`, `SendGridEmailService`, `PendingExpiryHostedService`, `NullRealtimeNotifier`).
   - **Presentation Layer (`MediCare.Web`)**: ASP.NET Core MVC with **Areas** (`Admin`, `Doctor`, `Reception`), **REST API Controllers** (`SlotsApiController`, `DrugsApiController`, `WhatsAppWebhookController`), **SignalR Hub** (`ReceptionHub` + `SignalRRealtimeNotifier`), **ViewComponents** (`ClinicBrandViewComponent`), **TagHelpers** (`StatusBadgeTagHelper`), and **HTML Helpers** (`TimeHtmlHelperExtensions`).

2. **Repository & Unit of Work Pattern**:
   - Generic `Repository<T>` (`MediCare.Infrastructure/Persistence/Repositories/Repository.cs`) wraps `DbSet<T>` with `Query()`, `GetByIdAsync`, `FindAsync`, `FirstOrDefaultAsync`, `AnyAsync`, `CountAsync`, `AddAsync`, `Update`, `Remove`.
   - `UnitOfWork` coordinates `ApplicationDbContext` transactions (`BeginTransactionAsync`, `CommitTransactionAsync`, `RollbackTransactionAsync`) and `SaveChangesAsync`.

3. **State Machine Pattern**:
   - `AppointmentStateMachine` enforces valid lifecycle transitions:
     - `Pending` → `Confirmed`, `Cancelled`
     - `Confirmed` → `Confirmed`, `CheckedIn`, `Cancelled`
     - `CheckedIn` → `InProgress`, `Cancelled`
     - `InProgress` → `Completed`, `Cancelled`
     - `Completed` and `Cancelled` are terminal states.

4. **Dependency Injection & Strategy Pattern**:
   - `AddApplication()` and `AddInfrastructure(configuration)` register scoped services, validators, and conditional `IWhatsAppService` (`WhatsAppCloudService` when `WhatsApp:Enabled == true`, otherwise `MockWhatsAppService`).
   - `IRealtimeNotifier` defaults to `NullRealtimeNotifier` in Infrastructure (`TryAddScoped`) and is overridden by `SignalRRealtimeNotifier` in `MediCare.Web`.

---

## 4. Component Communication Flow

```text
Browser / Razor Views / JS (jQuery, Bootstrap 5 RTL/LTR, SignalR, Toastr, SweetAlert2)
   │
   ├── HTTP MVC / Form POST (with AntiForgeryToken) ──► Area / Public Controllers
   ├── AJAX / Fetch JSON ──────────────────────────────► /api/slots, /api/drugs/*, /StaffChat/*, Dashboard JSON actions
   ├── WebSockets (SignalR) ───────────────────────────► /hubs/reception (ReceptionHub)
   └── Meta WhatsApp Cloud Webhook ────────────────────► /api/whatsapp/webhook (WhatsAppWebhookController)
                                                               │
                                                               ▼
                                                    MediCare.Application Services
                                                    (AppointmentService, BillingService, VisitService,
                                                     BotFlowEngine, StaffChatService, AuditService)
                                                               │
                                                               ▼
                                                    IUnitOfWork / IRepository<T>
                                                    ──► ApplicationDbContext (EF Core) ──► SQL Server (MediCareDB)
```

---

## 5. Authentication & Authorization Mechanism
- **ASP.NET Core Identity** (`ApplicationUser` extending `IdentityUser`, `ApplicationRole` extending `IdentityRole`) backed by `ApplicationDbContext`.
- **Cookie Authentication** configured in `Program.cs`:
  - `LoginPath = "/Account/Login"`
  - `LogoutPath = "/Account/Logout"`
  - `AccessDeniedPath = "/Account/AccessDenied"`
  - `ExpireTimeSpan = 12 hours`
- **Password & Lockout Policy** (`MediCare.Infrastructure/DependencyInjection.cs`):
  - Minimum length: `8`, requires digit, lowercase, and uppercase; non-alphanumeric not required.
  - Lockout: `5` failed attempts trigger a `15-minute` lockout.
  - Unique email required (`RequireUniqueEmail = true`).
- **Role-Based Access Control (`AppRoles`)**:
  - `Admin`: Full access to `/Admin/*`, plus `/Doctor/*`, `/Reception/*`, `/StaffChat/*`, `/api/drugs/custom`.
  - `Doctor`: Access to `/Doctor/*`, `/StaffChat/*`, `/api/drugs/custom`.
  - `Reception`: Access to `/Reception/*`, `/StaffChat/*`.
  - Public patients have **no login accounts**; they book anonymously and verify via WhatsApp `MC-XXXXXX` codes.

---

## 6. External Integrations & Frontend Technologies
- **SQL Server / LocalDB**: Primary relational database (`MediCareDB`).
- **Meta WhatsApp Cloud API** (`WhatsAppCloudService` via `HttpClient`): Sends session-window text, interactive list menus, and prescription PDFs (`v20.0`/`graph.facebook.com` style endpoints) only within an open 24-hour inbound window.
- **SendGrid** (`SendGridEmailService` via `HttpClient`): Sends password reset emails when `SendGrid:ApiKey` is configured; otherwise logs a mock message.
- **QuestPDF + QRCoder**: Generates on-demand A4 RTL Arabic prescription PDFs with embedded QR verification codes and optional per-doctor background templates and signatures.
- **Frontend Stack**:
  - Razor Views (`.cshtml`) with `_Layout.cshtml` (public), `_DashboardLayout.cshtml` (staff), `_AuthLayout.cshtml` (login/reset).
  - **Bootstrap 5.3.3** (dynamically switching between `bootstrap.rtl.min.css` and `bootstrap.min.css` via `medicare-i18n.js`).
  - **Bootstrap Icons 1.11.3**, **jQuery 3.7.1**, **Toastr**, **SweetAlert2**, **SignalR JS Client 8.0.7**.
  - Custom CSS (`wwwroot/css/medicare-theme.css`) supporting Light/Dark themes (`data-theme="light|dark"` in `localStorage`) and Arabic/English UI translation (`wwwroot/js/medicare-i18n.js` via `mc_lang` in `localStorage`).

---

## 7. Configuration & Environment Requirements
- **SDK**: .NET 8.0 target framework (solution verified on machine with .NET SDK `10.0.401`).
- **Configuration Files**:
  - `MediCare.Web/appsettings.json`: Connection string (`DefaultConnection`), `WhatsApp` settings, `SendGrid` settings, `Logging`, `AllowedHosts`.
  - `MediCare.Web/appsettings.Development.json`: Development logging and WhatsApp credentials override.
  - `MediCare.Web/Properties/launchSettings.json`: Profiles `http` (`http://localhost:5063`), `https` (`https://localhost:7095;http://localhost:5063`), and `IIS Express`.
