# MediCare – API & SignalR Hub Documentation

*(Note: The application does not configure Swagger/OpenAPI; all endpoints below were extracted directly from MVC and API controllers.)*

---

## 1. REST API Controllers

### 1.1 `SlotsApiController` (`/api/slots`)
- **`GET /api/slots`**
  - **Purpose**: Returns all generated time slots for a doctor on a specific date, indicating availability.
  - **Auth**: Anonymous (`[AllowAnonymous]` / no `[Authorize]`).
  - **Query Parameters**:
    - `doctorId` (`int`, required, `> 0`)
    - `date` (`DateOnly`, `YYYY-MM-DD`, required)
    - `serviceId` (`int?`, optional — overrides `Doctor.SlotMinutes` with `Service.Duration`)
  - **200 OK Response**:
    ```json
    [
      {
        "startAt": "2026-12-18T10:00",
        "endAt": "2026-12-18T10:20",
        "label": "10:00",
        "isAvailable": true
      }
    ]
    ```
  - **Error Responses**:
    - `400 Bad Request`: `{ "error": "doctorId is required." }`
    - `404 Not Found`: `{ "error": "الطبيب غير موجود." }`

---

### 1.2 `DrugsApiController` (`/api/drugs`)
- **`GET /api/drugs/brands`**
  - **Purpose**: Searches `DrugBrands` by English name, Arabic name, Arabic search name, or active ingredient, ordered by `UsageCount` descending.
  - **Auth**: Anonymous (no `[Authorize]`).
  - **Query Parameters**: `term` (`string`, default `""`), `take` (`int`, clamped `1..50`, default `20`).
  - **200 OK Response**: Array of `{ id, nameEn, nameAr, activeIngredient, company }`.

- **`GET /api/drugs/forms`**
  - **Purpose**: Lists distinct `DosageForms` available for a given `brandId`.
  - **Auth**: Anonymous.
  - **Query Parameters**: `brandId` (`int`, required, `> 0`).
  - **200 OK / 400 Bad Request**: Array of `{ id, nameEn, nameAr }` or `{ "error": "brandId is required." }`.

- **`GET /api/drugs/options`**
  - **Purpose**: Lists `Drugs` matching `brandId` and `dosageFormId`, including global drugs and custom drugs for `doctorId`.
  - **Auth**: Anonymous.
  - **Query Parameters**: `brandId` (`int`, required), `dosageFormId` (`int`, required), `doctorId` (`int?`, optional).
  - **200 OK / 400 Bad Request**: Array of `{ id, brandId, dosageFormId, concentration, fullNameEn, fullNameAr, price, isCustom }`.

- **`POST /api/drugs/custom`**
  - **Purpose**: Quick-adds a custom `Drug` (and creates `DrugBrand` if missing).
  - **Auth**: Required — Roles: `Doctor`, `Admin` (`[Authorize(Roles = "Doctor,Admin")]`).
  - **Request Body**:
    ```json
    {
      "doctorId": 1,
      "brandNameEn": "CustomMed",
      "brandNameAr": "دواء مخصص",
      "dosageFormId": 1,
      "concentration": "500mg",
      "price": "50"
    }
    ```
  - **200 OK**: Returns created `DrugOptionDto`.
  - **400 Bad Request**: `{ "error": "BrandNameEn and DosageFormId are required." }`.

---

### 1.3 `WhatsAppWebhookController` (`/api/whatsapp/webhook`)
- **`GET /api/whatsapp/webhook`**
  - **Purpose**: Meta WhatsApp Cloud API webhook verification handshake.
  - **Auth**: `[AllowAnonymous]`.
  - **Query Parameters**: `hub.mode`, `hub.verify_token`, `hub.challenge`.
  - **Responses**: `200 OK` with `challenge` if `hub.mode == "subscribe"` and token matches `WhatsApp:VerifyToken`; otherwise `403 Forbidden`.

- **`POST /api/whatsapp/webhook`**
  - **Purpose**: Receives inbound WhatsApp messages (`text`, `interactive` button/list replies, `audio`) and delivery status updates (`delivered`, `read`, `failed`, `sent`), routing messages to `IBotFlowEngine.HandleAsync`.
  - **Auth**: `[AllowAnonymous]` *(Note: does not validate `X-Hub-Signature-256`)*.
  - **200 OK**: Empty `Ok()` after processing.

---

## 2. Internal Staff Chat Endpoints (`StaffChatController`)
All endpoints require `[Authorize(Roles = "Admin,Doctor,Reception")]`.

| Method | Route | Anti-Forgery | Request | Response |
|---|---|---|---|---|
| `GET` | `/StaffChat/State` | No | — | `{ currentUserId, unreadCount, latestMessageId, messages: [...] }` |
| `POST` | `/StaffChat/Send` | Required | `{ "body": "..." }` (1–1000 chars) | `200 OK` `StaffChatMessageDto` / `400` `{ error }` |
| `POST` | `/StaffChat/MarkRead` | Required | `{ "lastReadMessageId": 12 }` (optional) | `200 OK` `{ "unreadCount": 0 }` |

---

## 3. Area JSON Endpoints (AJAX Helpers)

### Reception (`/Reception/Dashboard/*`, Roles: `Reception`, `Admin`)
- `GET /Reception/Dashboard/GetBoardPartial?date=&doctorId=` → HTML partial `_TodayBoardRows`
- `GET /Reception/Dashboard/GetPendingBoardPartial?date=&doctorId=` → HTML partial `_PendingBoardRows`
- `GET /Reception/Dashboard/GetDayCounters?date=&doctorId=` → `{ todayBookings, checkedInCount, remainingCount, pendingCount, moneyCollectedToday }`
- `GET /Reception/Dashboard/GetSlots?doctorId=&date=&serviceId=` → `[{ startAt, label, isAvailable }]`
- `GET /Reception/Dashboard/GetSuggestedStart?doctorId=&date=&serviceId=` → `{ suggestedStart, label, hasWorkingHours, isOnTimeOff, message }`
- `GET /Reception/Dashboard/LookupPatientByPhone?phone=` → `{ found, patients: [...] }`
- `GET /Reception/Dashboard/SearchPatients?term=` → `[{ id, fullName, phone, age, gender, chronicConditions, isPhoneVerified }]`

### Doctor (`/Doctor/*`, Roles: `Doctor`, `Admin`)
- `GET /Doctor/Dashboard/GetAppointmentDates?doctorId=&year=&month=` → `{ "yyyy-MM-dd": count }`
- `GET /Doctor/Visit/SearchBrands?term=` → `DrugBrandDto[]`
- `GET /Doctor/Visit/GetDosageForms?brandId=` → `DosageFormDto[]`
- `GET /Doctor/Visit/GetDrugs?brandId=&dosageFormId=&doctorId=` → `DrugOptionDto[]`
- `POST /Doctor/Visit/QuickAddCustomDrug` → `DrugOptionDto` (JSON body)

---

## 4. SignalR Hub (`/hubs/reception` — `ReceptionHub`)

| Hub Method / Event | Direction | Auth | Description |
|---|---|---|---|
| `JoinReceptionGroup()` | Client → Server | None *(unprotected)* | Joins `"Reception"` group |
| `JoinDoctorGroup(int doctorId)` | Client → Server | None *(unprotected)* | Joins `"Doctor_{doctorId}"` group |
| `JoinStaffChatGroup()` | Client → Server | `Admin, Doctor, Reception` | Joins `"StaffChat"` group |
| `QueueUpdated(int doctorId)` | Server → Client | — | Broadcast to `Reception` and `Doctor_{doctorId}` on booking/status/payment changes |
| `StaffMessageReceived(StaffChatMessageDto)` | Server → Client | — | Broadcast to `StaffChat` on new chat message |
