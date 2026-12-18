# MediCare – Setup & Installation Guide

## 1. Prerequisites
- **.NET SDK**: .NET 8.0 SDK (or newer compatible SDK; verified environment has `.NET 10.0.401` targeting `net8.0`).
- **Database**: SQL Server LocalDB (`(localdb)\MSSQLLocalDB`) or SQL Server 2019/2022+.
- **IDE (Optional)**: Visual Studio 2022+ or VS Code with C# Dev Kit.

---

## 2. Configuration (`appsettings.json`)
Configure `MediCare.Web/appsettings.json` (or use `dotnet user-secrets` for sensitive values):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=MediCareDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  },
  "WhatsApp": {
    "Enabled": false,
    "PhoneNumberId": "<YOUR_META_PHONE_NUMBER_ID>",
    "AccessToken": "<YOUR_META_ACCESS_TOKEN>",
    "VerifyToken": "<YOUR_WEBHOOK_VERIFY_TOKEN>",
    "AppSecret": "<YOUR_META_APP_SECRET>"
  },
  "SendGrid": {
    "ApiKey": "<YOUR_SENDGRID_API_KEY>",
    "FromEmail": "noreply@medicare.local",
    "FromName": "MediCare Clinic"
  }
}
```
> **Tip**: Set `"WhatsApp:Enabled": false` in local development if you want `MockWhatsAppService` (DB/log-only) instead of live Meta Graph API calls.

---

## 3. Database Setup & Migrations
`Program.cs` calls `await IdentitySeeder.SeedAsync(app.Services);` on startup, which automatically runs:
1. `await context.Database.MigrateAsync();` (creates `MediCareDB` and applies EF Core migrations).
2. Seeds `AppRoles` (`Admin`, `Doctor`, `Reception`), default staff accounts (`admin@medicare.local`, `doctor@medicare.local`, `reception@medicare.local`), default `ClinicSettings`, and 3 default `Services`.

To run migrations manually from the solution root (`MediCare/`):
```powershell
dotnet ef database update --project MediCare.Infrastructure --startup-project MediCare.Web
```

*(Note: `DosageForms`, `DrugBrands`, and `Drugs` are excluded from EF migrations if populated separately via an external Egyptian drugs dataset/`eg_drugs`.)*

---

## 4. Running the Application
From the solution root (`e:\Final Project DEPI\MediCare\MediCare`):

```powershell
dotnet restore
dotnet build
dotnet run --project MediCare.Web
```

---

## 5. Accessing the Application
Based on `MediCare.Web/Properties/launchSettings.json`:
- **Public Website**: `https://localhost:7095/` or `http://localhost:5063/`
- **Public Booking Page**: `https://localhost:7095/book`
- **Staff Login**: `https://localhost:7095/Account/Login`
- **Admin Dashboard**: `https://localhost:7095/Admin/Dashboard` (requires `Admin` role)
- **Doctor Dashboard**: `https://localhost:7095/Doctor/Dashboard` (requires `Doctor` or `Admin` role)
- **Reception Dashboard**: `https://localhost:7095/Reception/Dashboard` (requires `Reception` or `Admin` role)
- **API Documentation**: Not available (no Swagger/OpenAPI configured; see [API_DOCUMENTATION.md](file:///E:/Final%20Project%20DEPI/MediCare/MediCare/Documentation/API_DOCUMENTATION.md)).
