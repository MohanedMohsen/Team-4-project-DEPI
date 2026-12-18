# MediCare – Login Credentials & User Roles Guide

## 1. User Roles (`AppRoles`)

Defined in `MediCare.Domain/Constants/AppRoles.cs`:

| Role | Constant | Access Areas & Permissions |
|---|---|---|
| **Administrator** | `Admin` | `/Admin/*`, `/Doctor/*`, `/Reception/*`, `/StaffChat/*`, `POST /api/drugs/custom` |
| **Doctor** | `Doctor` | `/Doctor/*`, `/StaffChat/*`, `POST /api/drugs/custom` |
| **Reception** | `Reception` | `/Reception/*`, `/StaffChat/*` |
| **Patient** | *(None — Unauthenticated)* | Public portal (`/`, `/book`, `/booking/confirmation/{id}`), `/api/slots`, and WhatsApp bot. Patients do **not** have login accounts. |

*(Note: `IdentitySeeder.cs` actively migrates legacy `"Receptionist"` role names to `"Reception"` and removes any legacy `"Patient"` role on startup.)*

---

## 2. Verified Seeded Demo Accounts

All demo accounts below were **directly verified** in `MediCare.Infrastructure/Persistence/Seeders/IdentitySeeder.cs`, which runs automatically at application startup (`Program.cs` line 29: `await IdentitySeeder.SeedAsync(app.Services);`):

| Role | Email | Password | Discovery Source | Condition for Seeding |
|---|---|---|---|---|
| **Admin** | `admin@medicare.local` | `Admin@123456` | `IdentitySeeder.cs` (L45–64) | Created if `admin@medicare.local` does not exist |
| **Doctor** | `doctor@medicare.local` | `Doctor@123456` | `IdentitySeeder.cs` (L66–118) | Created if `Doctors` table is empty |
| **Reception** | `reception@medicare.local` | `Reception@123` | `IdentitySeeder.cs` (L120–147) | Created if `Receptionists` table is empty |

### Important Verification Notes
- **Database Presence**: Because this audit is strictly read-only and did not execute the web app or query a live SQL Server instance, runtime presence in your local `MediCareDB` depends on whether the application has been started at least once against that database (or if passwords were later changed).
- **Password Storage**: ASP.NET Core Identity hashes passwords using PBKDF2 (`PasswordHasher<ApplicationUser>`) in `AspNetUsers.PasswordHash`; existing hashed passwords in the database cannot be reversed or recovered.

---

## 3. How to Log In
1. Start `MediCare.Web` and navigate to `/Account/Login`.
2. Enter the **Email** and **Password** for the desired role.
3. On successful login (`User.IsActive == true`), the system redirects automatically based on role:
   - `Admin` → `/Admin/Dashboard`
   - `Doctor` → `/Doctor/Dashboard`
   - `Reception` → `/Reception/Dashboard`

---

## 4. User Creation & Password Reset Procedures

### Creating New Staff Users
- **Via UI**: Log in as `Admin` → go to `/Admin/Users` → click **إضافة مستخدم جديد** (`/Admin/Users/Create`).
- **Password Rules**: Minimum 8 characters, must contain uppercase, lowercase, and a digit (non-alphanumeric optional).

### Password Reset Procedure
1. **Authenticated Self-Service**: Any signed-in staff user can change their password at `/Account/Profile` by providing `CurrentPassword` and `NewPassword`.
2. **Forgot Password Flow (`/Account/ForgotPassword`)**:
   - Generates a reset token and calls `SendGridEmailService.SendAsync`.
   - **Limitation**: In `appsettings.json`, `SendGrid:ApiKey` is empty by default, so `SendGridEmailService` only writes a log entry (`"SendGrid ApiKey not configured. Mock email..."`) and does **not** send an actual email.
3. **Admin Reset**: Currently **not implemented** in `/Admin/Users/Edit`. If a staff member forgets their password without SendGrid configured, an administrator must either configure `SendGrid:ApiKey` or reset/re-create the account via database/Identity tools.
