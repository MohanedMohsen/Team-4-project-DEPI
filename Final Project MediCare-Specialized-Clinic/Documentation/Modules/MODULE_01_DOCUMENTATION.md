# Module 01: Identity, Clinic Administration & Governance

## A. Module Overview

### What Does This Module Do?
This module manages authentication, role-based access control (RBAC), staff user lifecycle (`Admin`, `Doctor`, `Reception`), doctor profile and prescription template assets, clinic-wide configuration and branding (`ClinicSettings`), the medical service catalog (`Service`), outbound transactional emails (`IEmailSender`), and system-wide audit logging (`IAuditService`).

### Why Does the System Need It?
Every other module in MediCare depends on authenticated staff identities, role permissions, clinic policies (such as deposit percentage, cancellation window, and pending booking expiry), and active medical services. Centralizing identity, configuration, and auditability in one module prevents security gaps and configuration drift.

### Business Problems Solved
- **Role-Scoped Access Control**: Ensures only authorized staff (`Admin`, `Doctor`, `Reception`) can access their respective dashboards and APIs, with account lockout after failed attempts and active/inactive toggling.
- **Dynamic Clinic Configuration**: Allows administrators to update clinic name, address, WhatsApp Phone Number ID, deposit rules, payment instructions, public URL slug, and branding images without redeploying code.
- **Doctor Branding & Prescription Setup**: Stores each doctor's specialty, consultation/slot duration, profile photo, digital signature, and custom prescription background template with millimeter margins.
- **Accountability & Compliance**: Records critical mutations (user creation/editing, clinic settings updates, bookings, payments, visit completion/cancellation) in an immutable `AuditLogs` table.

### Main Responsibilities
1. ASP.NET Core Identity authentication, cookie management, password reset via SendGrid/mock email, and user profile management.
2. Staff account provisioning (`Doctor` and `Receptionist` linked records) and role management.
3. Clinic settings & public landing page data aggregation.
4. Medical `Service` catalog CRUD and activation toggling.
5. Centralized `IAuditService` logging and admin audit log viewer.

---

## B. Complete Feature Breakdown

| Feature | Purpose | User Interaction |
|---|---|---|
| **Login & Lockout** | Authenticates staff via email/password with 5-attempt lockout (15 min) and active-status check. | Staff submit `/Account/Login`; redirected by role to `Admin`, `Doctor`, or `Reception` dashboard. |
| **Forgot & Reset Password** | Generates Identity password-reset tokens and emails a reset link. | User submits `/Account/ForgotPassword`; clicks emailed link to `/Account/ResetPassword`. |
| **Self-Service Profile** | Allows logged-in staff to update name, phone, preferred language, and password. | Staff visit `/Account/Profile` and submit updates. |
| **User & Staff Management** | Admin creates/edits `Admin`, `Doctor`, or `Reception` accounts, uploads doctor images/signatures/templates, and toggles `IsActive`. | Admin uses `/Admin/Users` (`Index`, `Create`, `Edit`, `ToggleActive`). |
| **Service Catalog Management** | Admin creates, edits, and activates/deactivates clinic services (name, duration in minutes, price). | Admin uses `/Admin/Services` (`Index`, `Create`, `Edit`, `ToggleActive`). |
| **Clinic Settings & Branding** | Admin configures clinic metadata, deposit rules, payment instructions, cancellation/expiry windows, SEO/slug, and uploads `hero-doctor.png` / `clinic-logo.png`. | Admin uses `/Admin/Settings`. |
| **Admin Dashboard KPIs** | Displays high-level counts: total doctors, active services, and today's bookings. | Admin visits `/Admin/Dashboard`. |
| **Audit Log Viewer** | Displays the latest 150 audit entries with optional entity name filtering. | Admin visits `/Admin/AuditLogs`. |
| **Public Clinic Landing** | Serves the clinic's public homepage (`/`) with active services, public doctors, and clinic stats. | Visitors/patients open `/` (`HomeController.Index`). |

---

## C. Complete Code Structure

### Domain Layer (`MediCare.Domain`)
- `Constants/AppRoles.cs`: Defines `Admin`, `Doctor`, `Reception` role constants and `All` array.
- `Entities/ApplicationUser.cs`: Extends `IdentityUser` with `FullName`, `PreferredLanguage`, `IsActive`, `CreatedAt`, and navigation properties `Doctor` and `Receptionist`.
- `Entities/ApplicationRole.cs`: Extends `IdentityRole`.
- `Entities/Doctor.cs`: Doctor profile, consultation/slot timing, public visibility, and prescription template layout settings.
- `Entities/Receptionist.cs`: Receptionist profile linked to `ApplicationUser` with `HireDate`.
- `Entities/Service.cs`: Clinic medical service (`Name`, `Duration`, `Price`, `IsActive`).
- `Entities/ClinicSettings.cs`: Singleton-style clinic configuration table.
- `Entities/AuditLog.cs`: Audit trail entry (`UserId`, `Action`, `Entity`, `EntityId`, `OldJson`, `NewJson`, `At`).
- `Interfaces/IEmailSender.cs`: Abstraction for sending emails (`SendAsync`).

### Application Layer (`MediCare.Application`)
- `Interfaces/ServiceInterfaces.cs`: Defines `IAuditService`.
- `Services/AuditService.cs`: Implements `IAuditService` using `IUnitOfWork` and `System.Text.Json`.

### Infrastructure Layer (`MediCare.Infrastructure`)
- `Persistence/Configurations/IdentityAndPeopleConfiguration.cs`: EF Core fluent configs for `ApplicationUser`, `Doctor`, `Receptionist`, and `Patient`.
- `Persistence/Configurations/WhatsAppAndSystemConfiguration.cs`: Contains EF Core configs for `ClinicSettings` and `AuditLog`.
- `Persistence/Seeders/IdentitySeeder.cs`: Seeds roles, default Admin/Doctor/Reception users, sample services, clinic settings, and drug/patient seed data on startup.
- `Services/SendGridEmailService.cs`: Implements `IEmailSender` via SendGrid v3 REST API (`HttpClient`), falling back to structured logging if `SendGrid:ApiKey` is missing.

### Web Layer (`MediCare.Web`)
- `Controllers/AccountController.cs`: Login, Logout, ForgotPassword, ResetPassword, Lockout, AccessDenied, Profile.
- `Controllers/HomeController.cs`: Public landing page (`/`).
- `Areas/Admin/Controllers/DashboardController.cs`: Admin overview KPIs.
- `Areas/Admin/Controllers/UsersController.cs`: Staff CRUD, role assignment, doctor asset uploads (`wwwroot/uploads/doctors/{profiles|signatures|templates}`).
- `Areas/Admin/Controllers/ServicesController.cs`: Medical service CRUD.
- `Areas/Admin/Controllers/SettingsController.cs`: Clinic settings & branding image uploads (`wwwroot/images`).
- `Areas/Admin/Controllers/AuditLogsController.cs`: Audit log listing & filtering.
- `Models/AuthViewModels.cs`: `LoginViewModel`, `ForgotPasswordViewModel`, `ResetPasswordViewModel`, `ProfileViewModel` + FluentValidation validators.
- `Areas/Admin/Models/AdminViewModels.cs`: `CreateUserVm`, `EditUserVm`, `ServiceVm`, `ClinicSettingsVm` + FluentValidation validators (`CreateUserVmValidator`, `ClinicSettingsVmValidator`).
- `ViewComponents/ClinicBrandViewComponent.cs`: Renders clinic branding in shared layouts.

---

## D. Detailed Code Explanation

### 1. `AccountController` (`MediCare.Web/Controllers/AccountController.cs`)
- **Dependencies**: `UserManager<ApplicationUser>`, `SignInManager<ApplicationUser>`, `IEmailSender`, `IValidator<LoginViewModel>`, `IValidator<ForgotPasswordViewModel>`, `IValidator<ResetPasswordViewModel>`.
- **`Login(LoginViewModel model)`**:
  1. Validates `model` with `_loginValidator`.
  2. Looks up user by trimmed email (`_userManager.FindByEmailAsync`).
  3. Rejects if `user is null || !user.IsActive` (prevents disabled staff from logging in).
  4. Calls `_signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true)`.
  5. If `result.IsLockedOut`, redirects to `Lockout`.
  6. On success, redirects to `ReturnUrl` (if local) or calls `RedirectByRoles(roles)` (`Admin` -> `/Admin/Dashboard`, `Doctor` -> `/Doctor/Dashboard`, `Reception` -> `/Reception/Dashboard`).
- **`ForgotPassword`**: Always sets the same `TempData["Success"]` message regardless of whether the email exists (prevents email enumeration). If found, generates a token via `_userManager.GeneratePasswordResetTokenAsync` and sends an HTML link via `_emailSender.SendAsync`.
- **`Profile` (POST)**: Updates `FullName`, `PreferredLanguage`, normalizes `PhoneNumber` via `PhoneNormalizer.NormalizeEgyptian`, and optionally changes password via `_userManager.ChangePasswordAsync` if both `CurrentPassword` and `NewPassword` are supplied.

### 2. `UsersController` (`MediCare.Web/Areas/Admin/Controllers/UsersController.cs`)
- **Authorization**: `[Area("Admin")]`, `[Authorize(Roles = AppRoles.Admin)]`.
- **`Create(CreateUserVm model)`**:
  1. Validates via `_createValidator` (checks non-empty name, email, valid Egyptian phone, password >= 8 chars, role).
  2. Creates `ApplicationUser` with `EmailConfirmed = true` and `IsActive = true`.
  3. Assigns `model.Role` via `_userManager.AddToRoleAsync`.
  4. If `model.Role == AppRoles.Doctor`: creates a `Doctor` record, saves to obtain `doctor.Id`, then saves optional `ProfileImage`, `SignatureImage`, and `PrescriptionTemplateImage` under `wwwroot/uploads/doctors/{folder}/{doctorId}_{guid}{ext}` (allowed extensions: `.png`, `.jpg`, `.jpeg`, `.webp`).
  5. If `model.Role == AppRoles.Reception`: creates a `Receptionist` record with `HireDate = DateOnly.FromDateTime(DateTime.Today)`.
  6. Logs `"CreateUser"` to `IAuditService`.
- **`Edit(EditUserVm model)`**:
  - Updates user fields and synchronizes role changes (`RemoveFromRolesAsync` / `AddToRoleAsync`).
  - For `Doctor` role, handles removing or replacing profile/signature/template images with path-traversal protection (`fullPath.StartsWith(allowedRoot)`), and clamps `TemplateTopMm` (0–120), `TemplateBottomMm` (0–120), `TemplateSideMm` (0–60).
  - Logs `"EditUser"` to `IAuditService`.

### 3. `SettingsController` (`MediCare.Web/Areas/Admin/Controllers/SettingsController.cs`)
- Validates `ClinicSettingsVm` using `ClinicSettingsVmValidator` (`DepositPercent` 0–100, `CancelWindowHours` 0–168, `PendingExpiryMinutes` 5–1440, `PublicSlug` required).
- Updates `ClinicSettings`, normalizes `PublicSlug` to lowercase, saves uploaded `HeroDoctorImage` (`hero-doctor.png`) and `ClinicLogoImage` (`clinic-logo.png`) to `wwwroot/images`, commits via `_unitOfWork.SaveChangesAsync()`, and logs `"UpdateClinicSettings"` via `_auditService`.

### 4. `AuditService` (`MediCare.Application/Services/AuditService.cs`)
- `LogAsync(userId, action, entity, entityId, oldValues, newValues)` serializes `oldValues` and `newValues` using `JsonSerializer.Serialize` and immediately calls `SaveChangesAsync`.

### 5. `SendGridEmailService` (`MediCare.Infrastructure/Services/SendGridEmailService.cs`)
- Reads `SendGrid:ApiKey`, `SendGrid:FromEmail`, `SendGrid:FromName` from `IConfiguration`.
- If `ApiKey` is blank, logs an informational message and returns without throwing (safe local development mode). Otherwise posts JSON payload to `https://api.sendgrid.com/v3/mail/send`.

---

## E. Database Explanation

| Table | Key Columns & Constraints | Relationships |
|---|---|---|
| `AspNetUsers` (`ApplicationUser`) | `Id` (PK, nvarchar 450), `FullName` (max 200, req), `PreferredLanguage` (max 10, req), `IsActive` (bool), `CreatedAt` (datetime2), `Email` (unique) | 1:1 optional with `Doctors`, 1:1 optional with `Receptionists` |
| `AspNetRoles` (`ApplicationRole`) | `Id` (PK), `Name` (`Admin`, `Doctor`, `Reception`) | M:N with `ApplicationUser` via `AspNetUserRoles` |
| `Doctors` | `Id` (PK), `UserId` (FK, unique), `Specialty` (max 150), `Bio` (max 2000), `AvgConsultMinutes`, `SlotMinutes`, `WhatsAppPhone` (max 20), `IsPublic`, `ProfileImagePath`, `SignaturePath`, `PrescriptionTemplatePath`, `TemplateTopMm`, `TemplateBottomMm`, `TemplateSideMm`, `TemplateHasSignature` | 1:1 `ApplicationUser` (`Restrict`); 1:N `WorkingHours`, `TimeOffs`, `Appointments`, `Visits`, `Prescriptions`, `CustomDrugs` |
| `Receptionists` | `Id` (PK), `UserId` (FK, unique), `HireDate` (date) | 1:1 `ApplicationUser` (`Restrict`) |
| `Services` | `Id` (PK), `Name` (max 200, req), `Duration` (int), `Price` (decimal 18,2), `IsActive` (bool) | 1:N `Appointments` (`Restrict`) |
| `ClinicSettings` | `Id` (PK), `ClinicName` (max 200), `Address` (max 500), `Phone` (max 20), `WhatsAppPhoneNumberId` (max 100), `DepositEnabled`, `DepositPercent` (decimal 5,2), payment instructions (max 500 each), `CancelWindowHours`, `PendingExpiryMinutes`, `PublicSlug` (unique, max 150), `SeoTitle` (max 200) | Standalone configuration table |
| `AuditLogs` | `Id` (PK), `UserId` (FK, nullable), `Action` (max 100), `Entity` (max 100), `EntityId` (max 100), `OldJson`, `NewJson`, `At` | N:1 `ApplicationUser` (`SetNull` on delete) |

**Identity Configuration (`MediCare.Infrastructure/DependencyInjection.cs`)**:
- Password rules: Digit required, lowercase required, uppercase required, non-alphanumeric NOT required, minimum length 8.
- Lockout: 15 minutes after 5 failed attempts.
- Unique email required.
- Cookie expiration: 12 hours (`Program.cs`).

---

## F. API & Endpoint Documentation

| HTTP | Route | Purpose | Parameters / Body | Auth | Responses / Errors |
|---|---|---|---|---|---|
| `GET` | `/Account/Login` | Render login page | `returnUrl` (query, optional) | Anonymous | `200 View`, or `302` if already authenticated |
| `POST` | `/Account/Login` | Authenticate user | Form `LoginViewModel` + AntiForgery | Anonymous | `302` to role dashboard, `302 Lockout`, or `200 View` with validation errors |
| `POST` | `/Account/Logout` | Sign out | AntiForgery | Authenticated | `302` to `/Home/Index` |
| `GET/POST` | `/Account/ForgotPassword` | Request password reset email | `ForgotPasswordViewModel` | Anonymous | `302 Login` with generic success TempData |
| `GET/POST` | `/Account/ResetPassword` | Reset password with token | `ResetPasswordViewModel` | Anonymous | `302 Login` or `200 View` with Identity errors |
| `GET/POST` | `/Account/Profile` | View/update current user profile | `ProfileViewModel` | `[Authorize]` | `200 View` / `302 Profile` |
| `GET` | `/` or `/Home/Index` | Public clinic landing page | None | Anonymous | `200 View` (`PublicClinic/Index.cshtml`) |
| `GET` | `/Admin/Dashboard/Index` | Admin KPI summary | None | `Admin` | `200 View` |
| `GET` | `/Admin/Users/Index` | List all users & roles | None | `Admin` | `200 View` |
| `GET/POST` | `/Admin/Users/Create` | Create user + Doctor/Receptionist profile | `CreateUserVm` (multipart/form-data) | `Admin` | `302 Index` or `200 View` with errors |
| `GET/POST` | `/Admin/Users/Edit/{id}` | Edit user, role & doctor assets | `id` (route), `EditUserVm` | `Admin` | `302 Index`, `404 NotFound`, or `200 View` |
| `POST` | `/Admin/Users/ToggleActive/{id}` | Enable/disable user account | `id` (route) + AntiForgery | `Admin` | `302 Index` or `404 NotFound` |
| `GET` | `/Admin/Services/Index` | List all services | None | `Admin` | `200 View` |
| `POST` | `/Admin/Services/Create` | Add medical service | `ServiceVm` + AntiForgery | `Admin` | `302 Index` (TempData Error if invalid) |
| `POST` | `/Admin/Services/Edit` | Update medical service | `ServiceVm` + AntiForgery | `Admin` | `302 Index` or `404 NotFound` |
| `POST` | `/Admin/Services/ToggleActive/{id}` | Toggle service `IsActive` | `id` (route) + AntiForgery | `Admin` | `302 Index` or `404 NotFound` |
| `GET/POST` | `/Admin/Settings/Index` | View/update clinic settings & logos | `ClinicSettingsVm` (multipart/form-data) | `Admin` | `302 Index`, `404 NotFound`, or `200 View` |
| `GET` | `/Admin/AuditLogs/Index` | View latest 150 audit logs | `entity` (query, optional) | `Admin` | `200 View` |

---

## G. Real Execution Flow

### Scenario: Admin Creates a New Doctor Account with Prescription Template
1. Admin submits `POST /Admin/Users/Create` with `CreateUserVm` (`Role = "Doctor"`, `Specialty`, `SlotMinutes`, `ProfileImage`, `PrescriptionTemplateImage`).
2. `UsersController.Create` validates the model via `CreateUserVmValidator` (including Egyptian phone check via `PhoneNormalizer.IsValidEgyptian`).
3. `UserManager.CreateAsync` hashes the password and inserts into `AspNetUsers`.
4. `UserManager.AddToRoleAsync` links the user to the `Doctor` role in `AspNetUserRoles`.
5. `UsersController` inserts a `Doctor` entity into `IUnitOfWork.Repository<Doctor>()` and calls `SaveChangesAsync()` to generate `doctor.Id`.
6. Uploaded images are validated against `[".png", ".jpg", ".jpeg", ".webp"]` and written to `wwwroot/uploads/doctors/{profiles|templates}/{doctorId}_{guid}{ext}`, storing relative paths on the `Doctor` entity.
7. `_unitOfWork.SaveChangesAsync()` persists the image paths.
8. `_auditService.LogAsync` writes a `"CreateUser"` entry into `AuditLogs` with `{ Email, Role }` in `NewJson`.
9. Controller sets `TempData["Success"]` and redirects to `/Admin/Users/Index`.

---

## H. Testing Guide

| Category | Test Case | Expected Result |
|---|---|---|
| **Positive** | Login with valid active Admin credentials at `/Account/Login` | Redirects to `/Admin/Dashboard/Index` with auth cookie set. |
| **Positive** | Admin creates a Doctor with valid Egyptian phone (`01012345678`) and `.png` signature | `AspNetUsers` + `Doctors` rows created; phone normalized to `+201012345678`; signature saved on disk; `AuditLog` created. |
| **Negative** | Login with a deactivated user (`IsActive = false`) | Login fails with `"بيانات الدخول غير صحيحة أو الحساب معطل."`. |
| **Negative** | Admin creates a Service with `Duration <= 0` or `Price < 0` | Redirects to `/Admin/Services/Index` with `TempData["Error"]`; no DB row added. |
| **Validation** | `ClinicSettings` submitted with `DepositPercent = 150` or `PendingExpiryMinutes = 2` | `ClinicSettingsVmValidator` fails; returns `200 View` with model errors. |
| **Authorization** | `Reception` user requests `GET /Admin/Settings/Index` | Returns `403` / redirects to `/Account/AccessDenied`. |
| **Database** | Attempt to delete an `ApplicationUser` who has a linked `Doctor` row | Blocked by SQL FK `DeleteBehavior.Restrict`. |
