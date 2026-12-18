# Module 05: Omnichannel Communication & Real-Time Collaboration

## A. Module Overview

### What Does This Module Do?
This module handles all real-time and messaging communication in MediCare:
1. **WhatsApp Cloud API Integration & Conversational Bot (`BotFlowEngine`)**: Receives Meta WhatsApp webhook events, verifies webhook subscriptions, deduplicates inbound messages, tracks 24-hour free customer-service windows (`WhatsAppConversation`), runs a multi-step Arabic booking/status/cancellation/verification-code bot, and sends outbound text, interactive menus, and PDF prescriptions (`WhatsAppCloudService` or `MockWhatsAppService`).
2. **Internal Staff Chat (`StaffChatService`)**: Provides an authenticated real-time chat widget for `Admin`, `Doctor`, and `Reception` staff with unread message counters (`ChatReadState`).
3. **SignalR Real-Time Notifications (`ReceptionHub`, `SignalRRealtimeNotifier`)**: Pushes live queue updates (`QueueUpdated`) to Reception and Doctor screens and broadcasts staff chat messages (`StaffMessageReceived`).

### Why Does the System Need It?
Patients interact primarily via WhatsApp to book appointments, verify web bookings (`MC-XXXXXX`), check their live queue position, and receive PDF prescriptions. Internally, receptionists and doctors need instant queue updates without refreshing the browser, plus a fast internal chat channel.

### Business Problems Solved
- **24-Hour WhatsApp Session Compliance**: `WhatsAppConversation.IsWindowOpen()` ensures free-form outbound messages and PDFs are only sent within 24 hours of the patient's last inbound message.
- **Idempotent Webhook Processing**: Deduplicates incoming Meta webhook retries using `WhatsAppMessage.WaMessageId` unique index.
- **Safe Local Development**: Automatically switches between `WhatsAppCloudService` and `MockWhatsAppService` based on `WhatsApp:Enabled` in configuration.
- **Zero-Refresh Clinic Boards**: SignalR `ReceptionHub` pushes `QueueUpdated` events whenever appointments are booked, confirmed, checked in, paid, or expired.

### Main Responsibilities
1. Meta WhatsApp webhook verification (`GET`) and payload ingestion (`POST`).
2. Conversational state machine (`Idle`, `Booking`, `Cancelling`, `TalkingToReception`) in `BotFlowEngine`.
3. Outbound WhatsApp messaging & media upload/download (`IWhatsAppService`).
4. Internal staff chat persistence, unread tracking, and broadcasting (`IStaffChatService`).
5. SignalR hub group management and real-time event dispatching (`IRealtimeNotifier`).

---

## B. Complete Feature Breakdown

| Feature | Purpose | User Interaction |
|---|---|---|
| **WhatsApp Webhook Verification & Ingestion** | Verifies Meta webhook token and parses incoming `messages` (text, interactive button/list replies, audio) and `statuses` (`sent`, `delivered`, `read`, `failed`). | Meta Cloud API calls `GET/POST /api/whatsapp/webhook`. |
| **Web Booking Verification (`MC-XXXXXX`)** | Detects `MC-\d{6}` codes in incoming WhatsApp messages and confirms the patient's pending web booking. | Patient clicks `wa.me` link from `/booking/confirmation/{id}` and sends prefilled message. |
| **Conversational WhatsApp Booking** | Guides patient step-by-step: `service` -> `day` -> `slot` -> `name` -> `confirm`, then books via `IAppointmentService.BookAsync`. | Patient chats with clinic WhatsApp number (`"حجز"`, `"1"`, etc.). |
| **My Appointment & Queue Position** | Lists upcoming appointments and live `#` queue position for checked-in patients. | Patient sends `"موعدي"`, `"دوري"`, or selects `my_appointment`. |
| **WhatsApp Cancellation** | Cancels the patient's next upcoming appointment. | Patient sends `"إلغاء"` or selects `cancel_booking`. |
| **Staff Internal Chat** | Allows Admin, Doctor, and Reception to send/read messages and clear unread badges. | Staff widget calls `GET /StaffChat/State`, `POST /StaffChat/Send`, `POST /StaffChat/MarkRead`. |
| **SignalR Live Queue & Chat** | Broadcasts `QueueUpdated` to `"Reception"` and `"Doctor_{doctorId}"` groups, and `StaffMessageReceived` to `"StaffChat"`. | Browser SignalR client connects to `/hubs/reception`. |

---

## C. Complete Code Structure

### Domain Layer (`MediCare.Domain`)
- `Entities/WhatsAppConversation.cs`: Tracks `Phone`, `State` (`ConversationState`), `ContextJson`, `LastInboundAt`, `WindowExpiresAt`, and `IsWindowOpen()`.
- `Entities/WhatsAppMessage.cs`: Stores inbound/outbound messages (`WaMessageId`, `Direction`, `Type`, `Body`, `MediaUrl`, `Status`, `RelatedAppointmentId`).
- `Entities/ChatMessage.cs`: Internal staff chat message (`SenderUserId`, `Body`, `SentAt`).
- `Entities/ChatReadState.cs`: Per-user read cursor (`UserId` PK, `LastReadMessageId`, `LastReadAt`).
- `Enums/ConversationState.cs`, `DeliveryStatus.cs`, `MessageDirection.cs`, `MsgType.cs`.
- `Interfaces/IWhatsAppService.cs`: Contract for `SendTextAsync`, `SendInteractiveMenuAsync`, `SendDocumentAsync`, `DownloadMediaAsync`.

### Application Layer (`MediCare.Application`)
- `Interfaces/ServiceInterfaces.cs`: Defines `IBotFlowEngine`, `IRealtimeNotifier`, `IStaffChatService`.
- `Services/BotFlowEngine.cs`: 417-line conversational bot engine.
- `Services/StaffChatService.cs`: Staff chat snapshot, send, and mark-as-read logic.
- `DTOs/AppointmentDtos.cs`: `BotIncomingMessageDto`, `BotReplyDto`.
- `DTOs/StaffChatDtos.cs`: `StaffChatMessageDto`, `StaffChatSnapshotDto`, `SendChatMessageDto`, `MarkChatReadDto`.
- `Validators/StaffChatValidators.cs`: `SendChatMessageDtoValidator`.
- `Common/ArabicTimeFormatter.cs`: Formats dates/times in Arabic (`ص` / `م`) for bot replies and chat timestamps.

### Infrastructure Layer (`MediCare.Infrastructure`)
- `Persistence/Configurations/WhatsAppAndSystemConfiguration.cs`: EF Core configs for `WhatsAppConversation`, `WhatsAppMessage`, `ChatMessage`, `ChatReadState`.
- `Services/WhatsAppCloudService.cs`: Meta Graph API v20.0 implementation (`HttpClient`).
- `Services/MockWhatsAppService.cs`: Local/dev DB-logging implementation when `WhatsApp:Enabled` is `false`.
- `Services/NullRealtimeNotifier.cs`: No-op fallback registered via `TryAddScoped` for non-Web hosts.

### Web Layer (`MediCare.Web`)
- `Controllers/Api/WhatsAppWebhookController.cs`: `[AllowAnonymous]` webhook controller at `/api/whatsapp/webhook`.
- `Controllers/StaffChatController.cs`: `[Authorize]` MVC/JSON controller at `/StaffChat`.
- `Hubs/ReceptionHub.cs`: SignalR hub mapped at `/hubs/reception`.
- `Services/SignalRRealtimeNotifier.cs`: Implements `IRealtimeNotifier` using `IHubContext<ReceptionHub>`.

---

## D. Detailed Code Explanation

### 1. `WhatsAppWebhookController` (`MediCare.Web/Controllers/Api/WhatsAppWebhookController.cs`)
- **`Verify(...)` (`GET`)**: Compares `hub.verify_token` against `_configuration["WhatsApp:VerifyToken"]` when `hub.mode == "subscribe"`; returns `200 Ok(challenge)` or `403 Forbidden`.
- **`Receive([FromBody] JsonElement payload)` (`POST`)**:
  - Iterates `entry[] -> changes[] -> value`.
  - If `statuses` is present, updates matching `WhatsAppMessage.Status` (`delivered`, `read`, `failed`, or `sent`).
  - If `messages` is present, extracts `from`, `id`, `text.body`, `interactive.button_reply.id` / `list_reply.id`, `audio.id`, and `contacts[0].profile.name`, then calls `_botFlowEngine.HandleAsync(...)`.

### 2. `BotFlowEngine` (`MediCare.Application/Services/BotFlowEngine.cs`)
- **Dependencies**: `IUnitOfWork`, `IAppointmentService`, `IWhatsAppService`.
- **`HandleAsync(BotIncomingMessageDto message)`**:
  1. Normalizes `FromPhone` via `PhoneNormalizer.NormalizeEgyptian`.
  2. Finds or creates `WhatsAppConversation`, updating `LastInboundAt = UtcNow` and `WindowExpiresAt = UtcNow.AddHours(24)`.
  3. Checks `WaMessageId` for duplicates in `WhatsAppMessages`; returns empty reply if already processed.
  4. Persists inbound `WhatsAppMessage`.
  5. Checks `VerificationCodeRegex()` (`MC-\d{6}`). If matched, calls `_appointmentService.ConfirmByVerificationCodeAsync`. If found, resets conversation to `Idle` and sends confirmation (or deposit instructions if `DepositStatus == Pending`).
  6. Routes by keyword/interactive ID or current `ConversationState`:
     - `new_booking` / `"حجز"` -> `StartBookingStepAsync` (lists active `Service`s for first public `Doctor`).
     - `my_appointment` / `"موعدي"` / `"دوري"` -> `HandleMyAppointmentAsync` (lists upcoming bookings + live `GetQueuePositionAsync`).
     - `cancel_booking` / `"إلغاء"` -> `HandleCancelAsync` (cancels nearest upcoming appointment).
     - `talk_reception` / `"استقبال"` -> sets state `TalkingToReception`.
     - `ConversationState.Booking` -> `ContinueBookingStepAsync` (walks `service` -> `day` -> `slot` -> `name` -> `confirm` using `BookingContext` serialized in `ContextJson`, then calls `_appointmentService.BookAsync`).
     - Fallback -> sends 4-button interactive menu via `_whatsAppService.SendInteractiveMenuAsync`.

### 3. `WhatsAppCloudService` vs `MockWhatsAppService`
- Registered in `MediCare.Infrastructure/DependencyInjection.cs` based on `WhatsApp:Enabled` boolean.
- Both enforce `conversation.IsWindowOpen()` before sending any outbound message/document.
- `WhatsAppCloudService` posts to `https://graph.facebook.com/v20.0/{phoneNumberId}/messages` (and `/media` for PDF upload) using `WhatsApp:AccessToken`, and persists outbound `WhatsAppMessage` records.

### 4. `StaffChatService` & `ReceptionHub`
- **`StaffChatService`**:
  - `GetSnapshotAsync(userId, take=80)`: Fetches latest `take` messages with `SenderUser.Doctor` and `SenderUser.Receptionist` to compute `SenderRoleLabel` (`"طبيب"`, `"الاستقبال"`, `"مدير النظام"`), plus `UnreadCount` (`Id > LastReadMessageId && SenderUserId != userId`).
  - `SendMessageAsync(senderUserId, rawBody)`: Validates non-empty and `<= 1000` chars, verifies `sender.IsActive`, inserts `ChatMessage`, updates sender's `ChatReadState`, and broadcasts via `_realtimeNotifier.NotifyStaffMessageAsync`.
- **`ReceptionHub`**:
  - `JoinReceptionGroup()` -> group `"Reception"` (note: currently lacks `[Authorize]` attribute, unlike `JoinStaffChatGroup`).
  - `JoinDoctorGroup(int doctorId)` -> group `"Doctor_{doctorId}"`.
  - `JoinStaffChatGroup()` -> `[Authorize(Roles = "Admin,Doctor,Reception")]`, group `"StaffChat"`.

---

## E. Database Explanation

| Table | Key Columns & Constraints | Relationships |
|---|---|---|
| `WhatsAppConversations` | `Id` (PK), `Phone` (max 20, req, **unique** `IX_WhatsAppConversations_Phone`), `State` (int), `ContextJson`, `LastInboundAt`, `WindowExpiresAt` | 1:N `WhatsAppMessages` (`Cascade`) |
| `WhatsAppMessages` | `Id` (PK), `ConversationId` (FK), `WaMessageId` (max 150, req, **unique** `IX_WhatsAppMessages_WaMessageId`), `Direction` (int), `Type` (int), `Body`, `MediaUrl` (max 1000), `Status` (int), `RelatedAppointmentId` (FK?), `CreatedAt` | N:1 `WhatsAppConversations` (`Cascade`); N:1 `Appointments` (`SetNull`) |
| `ChatMessages` | `Id` (PK), `SenderUserId` (FK, max 450, req), `Body` (max 1000, req), `SentAt` (**indexed** `IX_ChatMessages_SentAt`) | N:1 `AspNetUsers` (`Restrict`) |
| `ChatReadStates` | `UserId` (PK & FK, max 450), `LastReadMessageId` (int), `LastReadAt` | 1:1 `AspNetUsers` (`Cascade`) |

---

## F. API & Endpoint Documentation

| HTTP / Hub | Route | Purpose | Parameters / Body | Auth | Responses / Errors |
|---|---|---|---|---|---|
| `GET` | `/api/whatsapp/webhook` | Meta webhook verification | `hub.mode`, `hub.verify_token`, `hub.challenge` | `[AllowAnonymous]` | `200 challenge` or `403 Forbidden` |
| `POST` | `/api/whatsapp/webhook` | Receive Meta messages & statuses | JSON Meta webhook payload | `[AllowAnonymous]` | `200 OK` |
| `GET` | `/StaffChat/State` | Load last 80 messages & unread count | None | `Admin,Doctor,Reception` | `200 JSON StaffChatSnapshotDto` or `401` |
| `POST` | `/StaffChat/Send` | Send internal staff chat message | JSON `SendChatMessageDto` + AntiForgery | `Admin,Doctor,Reception` | `200 JSON StaffChatMessageDto` or `400` |
| `POST` | `/StaffChat/MarkRead` | Update user's `LastReadMessageId` | JSON `MarkChatReadDto` + AntiForgery | `Admin,Doctor,Reception` | `200 JSON { unreadCount = 0 }` |
| `SignalR` | `/hubs/reception` | Real-time hub (`JoinReceptionGroup`, `JoinDoctorGroup`, `JoinStaffChatGroup`) | `doctorId` for doctor group | `JoinStaffChatGroup` requires staff role | Emits `QueueUpdated`, `StaffMessageReceived` |

---

## G. Real Execution Flow

### Scenario: Patient Verifies a Web Booking via WhatsApp
1. Patient books online via Module 2 (`PublicClinicController.Book`), receiving `VerificationCode = "MC-482910"` and a `wa.me` link.
2. Patient sends `"تأكيد حجز MC-482910"` on WhatsApp. Meta Cloud API posts to `POST /api/whatsapp/webhook`.
3. `WhatsAppWebhookController.Receive` extracts `from`, `id`, and `text.body`, calling `IBotFlowEngine.HandleAsync`.
4. `BotFlowEngine` normalizes the phone, creates/updates `WhatsAppConversation` (opening the 24h window), checks `WaMessageId` deduplication, and logs the inbound `WhatsAppMessage`.
5. `VerificationCodeRegex()` matches `"MC-482910"`, so `BotFlowEngine` calls `IAppointmentService.ConfirmByVerificationCodeAsync`.
6. `AppointmentService` finds the `Appointment`, sets `Patient.IsPhoneVerified = true`, transitions `Pending -> Confirmed` (if no deposit is pending), saves, and triggers `SignalRRealtimeNotifier.NotifyQueueUpdatedAsync`.
7. `BotFlowEngine` resets the conversation to `Idle` and sends the confirmation message via `IWhatsAppService.SendTextAsync`, which logs the outbound `WhatsAppMessage`.

---

## H. Testing Guide

| Category | Test Case | Expected Result |
|---|---|---|
| **Positive** | `GET /api/whatsapp/webhook?hub.mode=subscribe&hub.verify_token={valid}&hub.challenge=123` | Returns `200 OK` with body `"123"`. |
| **Positive** | `POST /StaffChat/Send` with valid body by active Doctor | Persists `ChatMessage`, updates sender `ChatReadState`, broadcasts `StaffMessageReceived` to `"StaffChat"`. |
| **Negative** | Duplicate `POST /api/whatsapp/webhook` with same `WaMessageId` | `BotFlowEngine` detects duplicate and returns empty reply without double-booking. |
| **Negative** | `IWhatsAppService.SendTextAsync` when `WindowExpiresAt` is in the past | Returns `null` and logs blocked/skipped outbound message (24h window closed). |
| **Validation** | `POST /StaffChat/Send` with whitespace or > 1000 characters | `SendChatMessageDtoValidator` returns `400 BadRequest` with Arabic error message. |
| **Authorization** | Anonymous user calls `GET /StaffChat/State` | Redirected to `/Account/Login` (`401`/`302`). |
| **Database** | Attempt to insert two `WhatsAppConversation` rows for the same normalized `Phone` | Blocked by unique index `IX_WhatsAppConversations_Phone`. |
