# MediCare – Complete Manual QA Testing Guide

> **Execution Note**: This audit was performed as a static, read-only codebase inspection. No live browser or database mutations were executed against `MediCareDB`; therefore, all functional test cases below are marked **`Not Tested`** until executed by QA in a running environment.

---

## 1. Authentication & Authorization Tests

| ID | Feature | Role | Preconditions | Steps | Test Input | Expected Result | Status |
|---|---|---|---|---|---|---|---|
| **AUTH-01** | Successful Admin Login | Admin | App running, DB seeded | Open `/Account/Login`, enter credentials, submit | `admin@medicare.local` / `Admin@123456` | Redirected to `/Admin/Dashboard` | Not Tested |
| **AUTH-02** | Successful Doctor Login | Doctor | App running, DB seeded | Open `/Account/Login`, enter credentials, submit | `doctor@medicare.local` / `Doctor@123456` | Redirected to `/Doctor/Dashboard` | Not Tested |
| **AUTH-03** | Successful Reception Login | Reception | App running, DB seeded | Open `/Account/Login`, enter credentials, submit | `reception@medicare.local` / `Reception@123` | Redirected to `/Reception/Dashboard` | Not Tested |
| **AUTH-04** | Invalid Credentials | Anonymous | On `/Account/Login` | Enter wrong password and submit | `admin@medicare.local` / `WrongPass1` | Error: `البريد الإلكتروني أو كلمة المرور غير صحيحة.` | Not Tested |
| **AUTH-05** | Account Lockout (5 Failures) | Anonymous | Active user | Submit wrong password 5 consecutive times | 5x invalid password | Redirected to `/Account/Lockout` (15-min lockout) | Not Tested |
| **AUTH-06** | Unauthorized Role Access | Reception | Signed in as Reception | Navigate directly to `/Admin/Dashboard` or `/Doctor/Dashboard` | GET `/Admin/Dashboard` | Redirected to `/Account/AccessDenied` | Not Tested |
| **AUTH-07** | Inactive Account Login | Admin | User `IsActive = false` | Attempt login with valid password | Disabled user credentials | Rejected with `بيانات الدخول غير صحيحة أو الحساب معطل.` | Not Tested |
| **AUTH-08** | Profile Update & Password Change | Doctor | Signed in as Doctor | Open `/Account/Profile`, update phone & change password | `01012345678`, current + new password | Phone normalized to `+201012345678`, password updated | Not Tested |

---

## 2. Public Website & Online Booking Tests

| ID | Feature | Role | Preconditions | Steps | Test Input | Expected Result | Status |
|---|---|---|---|---|---|---|---|
| **PUB-01** | Public Landing Page | Anonymous | At least 1 public doctor & active service | Open `/` | — | Clinic name, stats, doctors, and services displayed | Not Tested |
| **PUB-02** | Online Appointment Booking | Anonymous | Doctor has working hours for selected date | Open `/book`, fill name/phone, pick doctor/service/date, click available slot, submit | Name: `أحمد علي`, Phone: `01012345678`, future slot | Redirects to `/booking/confirmation/{id}` with `MC-XXXXXX` code and `Pending` status | Not Tested |
| **PUB-03** | Invalid Egyptian Phone | Anonymous | On `/book` | Enter non-Egyptian or malformed phone and submit | Phone: `12345` | Validation error: `رقم الموبايل المصري غير صحيح.` | Not Tested |
| **PUB-04** | Duplicate / Max 2 Active Bookings | Anonymous | Phone already has 2 active future bookings | Attempt to book a 3rd future appointment with same phone | Same phone `01012345678` | Error: `عذراً، الحد الأقصى للحجوزات النشطة هو موعدين فقط لنفس رقم الموبايل.` | Not Tested |
| **PUB-05** | Theme Switching (Light/Dark) | Anonymous | On `/` or dashboard | Click `[data-mc-theme-toggle]` button | Click | `html[data-theme]` toggles `light` ↔ `dark`, persists on reload | Not Tested |
| **PUB-06** | Language Switching (AR/EN) | Anonymous | On `/` or dashboard | Click `[data-mc-lang-toggle]` button | Click | `html[dir]` toggles `rtl` ↔ `ltr`, Bootstrap RTL/LTR CSS swaps, `data-i18n` labels translate | Not Tested |
| **PUB-07** | Mobile Responsiveness | Anonymous | Browser DevTools at 375px width | Open `/`, `/book`, `/Reception/Dashboard` | Viewport `375x812` | Navbar collapses to hamburger, dashboard sidebar toggles via `#mcSidebarToggle` | Not Tested |

---

## 3. Admin Dashboard Tests

| ID | Feature | Role | Preconditions | Steps | Test Input | Expected Result | Status |
|---|---|---|---|---|---|---|---|
| **ADM-01** | Update Clinic Settings | Admin | Signed in as Admin | Open `/Admin/Settings`, update `ClinicName` & `PendingExpiryMinutes`, submit | `PendingExpiryMinutes = 45` | Saved, toast shown, `UpdateClinicSettings` logged in `/Admin/AuditLogs` | Not Tested |
| **ADM-02** | Create & Toggle Service | Admin | Signed in as Admin | Open `/Admin/Services`, fill Name/Duration/Price, submit; click `تعطيل` | `استشارة جلدية`, `20`, `250` | Service added and appears in table; toggle switches `مفعلة`/`معطلة` | Not Tested |
| **ADM-03** | Create Doctor with Signature & Template | Admin | Signed in as Admin | Open `/Admin/Users/Create`, select Role `Doctor`, fill fields, upload PNG signature & A4 template, submit | Email, `Doctor@123`, Specialty, PNG files | User + `Doctor` created, files saved under `wwwroot/uploads/doctors/`, `CreateUser` logged | Not Tested |
| **ADM-04** | Working Hours Overlap Validation | Admin | Doctor exists with Sun 10:00–18:00 | Open `/Admin/Schedules/WorkingHours`, add Sun 12:00–15:00 | `DayOfWeek=0`, `12:00`–`15:00` | Error: `يوجد تعارض مع فترة عمل مسجلة مسبقاً في نفس اليوم.` | Not Tested |
| **ADM-05** | Vacation Conflict Detection | Admin | Doctor has active appointment on target date | Open `/Admin/Schedules/Vacations`, add vacation covering that date | `FromDate`..`ToDate` with booking | Displays affected patients warning and requires `ForceCreate` confirmation | Not Tested |
| **ADM-06** | Audit Log Filtering | Admin | Actions logged | Open `/Admin/AuditLogs`, enter entity filter `ClinicSettings`, click بحث | `entity=ClinicSettings` | Table filters to `ClinicSettings` audit entries | Not Tested |

---

## 4. Reception & Billing Tests

| ID | Feature | Role | Preconditions | Steps | Test Input | Expected Result | Status |
|---|---|---|---|---|---|---|---|
| **REC-01** | Quick Book with Suggested Start & Payment | Reception | Doctor has working hours today | Open `/Reception/Dashboard/QuickBook`, verify `StartAt` auto-fills, enter patient & partial payment, submit | Name, `01112345678`, Amount `200` (of `350`), `ImmediateCheckIn=true` | Appointment `CheckedIn`, Invoice `Partial` (`Paid=200`, `Remaining=150`), SignalR updates boards | Not Tested |
| **REC-02** | Family Member Same Phone Lookup | Reception | Existing patient on `01012345678` | On `QuickBook`, enter `01012345678` and blur `#qbPhone`; enter a different name | Same phone, new name `سارة أحمد` | Existing patient chip shown; entering new name creates a separate `Patient` row | Not Tested |
| **REC-03** | Collect Remaining Balance | Reception | Appointment has `InvoiceRemaining > 0` | On `/Reception/Dashboard`, click `تحصيل المتبقي`, submit remaining amount | `Method=InstaPay`, remaining amount | Invoice becomes `Paid`, `Remaining=0`, `MoneyCollectedToday` KPI increments | Not Tested |
| **REC-04** | Confirm / Waive Deposit on Pending Booking | Reception | Pending booking with `DepositStatus=Pending` | In `بانتظار التأكيد` section, click `تأكيد العربون` or `إعفاء` | `Method=VodafoneCash` | Appointment moves to main queue as `Confirmed`; deposit status updates to `Paid` or `Waived` | Not Tested |
| **REC-05** | Cancel Appointment | Reception | Appointment in `Confirmed` or `CheckedIn` | Click `إلغاء` and confirm SweetAlert2 dialog | Confirm | Status becomes `Cancelled`, slot is freed for rebooking | Not Tested |

---

## 5. Doctor Consultation, Prescription & PDF/QR Tests

| ID | Feature | Role | Preconditions | Steps | Test Input | Expected Result | Status |
|---|---|---|---|---|---|---|---|
| **DOC-01** | Start Visit & Focus Mode | Doctor | Appointment in `Confirmed`/`CheckedIn` | On `/Doctor/Dashboard`, click `بدء الكشف` | Click | Status → `InProgress`, opens `/Doctor/Visit`, sidebar/topbar hidden | Not Tested |
| **DOC-02** | 3-Step Drug Search & Custom Drug | Doctor | In `/Doctor/Visit` | Type brand (min 2 chars), select form & drug, add to Rx; or use `#customDrugModal` | Brand `Panadol` | Drugs load from `/Doctor/Visit/SearchBrands` -> `GetDosageForms` -> `GetDrugs` | Not Tested |
| **DOC-03** | Save Visit, Attachment & Prescription | Doctor | In `/Doctor/Visit` | Enter Diagnosis/Notes, upload lab file, add Rx item, click Save | Diagnosis + 1 drug item | `Visit`, `Attachment`, and `Prescription` persisted; timeline updates | Not Tested |
| **DOC-04** | Finish Visit & Print/PDF with QR | Doctor | In `/Doctor/Visit` with Rx | Click `إنهاء الزيارة` | Click | Status → `Completed`, redirects to `/Doctor/Visit/Print/{id}`, QR code renders (`MEDICARE-RX-...`), PDF downloads cleanly | Not Tested |

---

## 6. API, WhatsApp & SignalR Tests

| ID | Feature | Role | Preconditions | Steps | Test Input | Expected Result | Status |
|---|---|---|---|---|---|---|---|
| **API-01** | Get Available Slots | Anonymous | Doctor with working hours | `GET /api/slots?doctorId=1&date=YYYY-MM-DD&serviceId=1` | Valid IDs & future date | `200 OK` JSON array of slots with `isAvailable` | Not Tested |
| **API-02** | WhatsApp Webhook Verification | Anonymous | `WhatsApp:VerifyToken` set | `GET /api/whatsapp/webhook?hub.mode=subscribe&hub.verify_token=...&hub.challenge=123` | Matching token | `200 OK` returning `123` (or `403` on mismatch) | Not Tested |
| **API-03** | WhatsApp Verification Code Flow | Anonymous | Pending web booking with `MC-XXXXXX` | POST Meta webhook payload with text `تأكيد حجز MC-XXXXXX` | Valid payload | `Patient.IsPhoneVerified = true`, Appointment → `Confirmed` (if no pending deposit) | Not Tested |
| **API-04** | Staff Chat Real-Time Broadcast | Doctor / Reception | Two browser sessions logged in | Send message from Reception chat drawer | `"المريض جاهز"` | Persisted in `ChatMessages`, Doctor receives `StaffMessageReceived` via SignalR with unread badge/toast | Not Tested |
