# Module 03: Clinical Visits, Prescriptions & Drug Catalog

## A. Module Overview

### What Does This Module Do?
This module powers the doctor's clinical consultation workspace and electronic prescribing system. It manages `Visit` records (diagnosis, clinical notes, voice notes), medical `Attachment` uploads (labs/radiology/documents), patient longitudinal medical timelines, electronic `Prescription` and `PrescriptionItem` creation, a structured Egyptian/bilingual drug catalog (`DrugBrand`, `DosageForm`, `Drug`) with popularity-ranked search and doctor-specific custom drugs, QR-verified print views, and Arabic RTL PDF prescription generation (`QuestPdfService`).

### Why Does the System Need It?
During a consultation, a doctor needs a unified workspace to review past visits, record clinical findings, attach lab/imaging files, prescribe medications quickly from a large drug catalog (or add custom ones), and produce a printable/shareable PDF prescription.

### Business Problems Solved
- **Structured E-Prescribing**: Eliminates handwritten prescription errors by linking each item to a standardized `Drug` (`DrugBrand` + `DosageForm` + `Concentration`) with dose, frequency, duration, and instructions.
- **Popularity-Ranked Drug Search**: Increments `DrugBrand.UsageCount` whenever a prescription is issued so frequently prescribed brands appear first.
- **Custom Doctor Drugs**: Allows doctors to add custom drugs (`IsCustom = true`, scoped to `DoctorId`) without polluting other doctors' custom lists.
- **Automated Prescription Delivery**: On `FinishVisit`, generates a PDF via QuestPDF (supporting custom doctor letterhead templates and signatures) and sends it to the patient via `IWhatsAppService.SendDocumentAsync` if a 24h WhatsApp session is open.

### Main Responsibilities
1. Clinical visit creation/updating (`SaveVisitAsync`) and voice note storage.
2. Medical attachment upload and persistence (`AddAttachmentAsync`).
3. Patient clinical timeline aggregation (`GetPatientTimelineAsync`).
4. Drug catalog querying (`SearchBrandsAsync`, `GetDosageFormsForBrandAsync`, `GetDrugsForBrandAndFormAsync`) and custom drug creation (`QuickAddCustomDrugAsync`).
5. Prescription persistence (`CreatePrescriptionAsync`), QR code print view, and QuestPDF rendering (`IPrescriptionPdfService`).

---

## B. Complete Feature Breakdown

| Feature | Purpose | User Interaction |
|---|---|---|
| **Visit Workspace** | Displays patient info, vitals, past timeline, current diagnosis/notes, attachments, and prescription builder. | Doctor opens `/Doctor/Visit/Index?appointmentId={id}` (auto-transitions appointment to `InProgress`). |
| **Save Visit & Voice Note** | Saves diagnosis, clinical notes, and optional audio voice note to `wwwroot/uploads/voicenotes`. | Doctor submits `POST /Doctor/Visit/SaveVisit`. |
| **Medical Attachments** | Uploads lab results, scans, or documents (`AttachmentKind`) to `wwwroot/uploads/attachments`. | Doctor submits `POST /Doctor/Visit/UploadAttachment`. |
| **Drug Catalog Search & Custom Add** | Cascading search: Brand (EN/AR/ingredient) -> Dosage Form -> Concentration/Drug; supports adding custom drugs. | Doctor UI calls `/Doctor/Visit/SearchBrands`, `GetDosageForms`, `GetDrugs`, `QuickAddCustomDrug` or `/api/drugs/*`. |
| **Save & Finish Prescription** | Issues `Prescription` + `PrescriptionItem`s, completes visit (`CompleteVisitAsync`), renders PDF, attempts WhatsApp delivery, and logs audit event. | Doctor clicks Save (`SavePrescription`) or Finish (`FinishVisit`). |
| **QR Print & PDF Export** | Generates A4 RTL PDF using doctor's custom template/signature or default clinic header, plus embedded QR verification payload (`MEDICARE-RX-{id}-P{pid}-D{did}-{date}`). | Doctor views `/Doctor/Visit/Print/{id}` or downloads `/Doctor/Visit/PrescriptionPdf/{id}`; Reception downloads via `/Reception/Dashboard/DownloadPrescription/{id}`. |
| **Cancel Visit (Doctor)** | Allows doctor to cancel an active visit with a reason and logs to `AuditLogs`. | Doctor submits `POST /Doctor/Visit/CancelVisit`. |

---

## C. Complete Code Structure

### Domain Layer (`MediCare.Domain`)
- `Entities/Visit.cs`: Clinical consultation record linked 1:1 to `Appointment`.
- `Entities/Attachment.cs`: Uploaded file metadata (`VisitId`, `FileName`, `BlobUrl`, `Kind`).
- `Entities/Prescription.cs`: Prescription header (`VisitId`, `DoctorId`, `PatientId`, `IssuedAt`, `Notes`).
- `Entities/PrescriptionItem.cs`: Line item (`PrescriptionId`, `DrugId`, `Dose`, `Frequency`, `DurationDays`, `Instructions`).
- `Entities/DrugBrand.cs`: Brand metadata (`NameEn`, `NameAr`, `SearchNameAr`, `ActiveIngredient`, `Company`, `Description`, `UsageCount`).
- `Entities/DosageForm.cs`: Dosage form lookup (`NameEn`, `NameAr`).
- `Entities/Drug.cs`: Specific drug product (`Id` non-identity, `BrandId`, `DosageFormId`, `Concentration`, `FullNameEn`, `FullNameAr`, `Barcode`, `Price`, `IsCustom`, `DoctorId`).
- `Enums/AttachmentKind.cs`: `Lab`, `Radiology`, `Document`, `Other` (as defined in enum).
- `Interfaces/IPrescriptionPdfService.cs`: `byte[] Render(Prescription prescription, ClinicSettings settings)`.

### Application Layer (`MediCare.Application`)
- `Interfaces/ServiceInterfaces.cs`: Defines `IVisitService`.
- `Services/VisitService.cs`: Implements all visit, prescription, timeline, attachment, and drug catalog operations.
- `DTOs/MedicalAndDrugDtos.cs`: `SaveVisitDto`, `PrescriptionItemInputDto`, `CreatePrescriptionDto`, `QuickAddCustomDrugDto`, `DrugBrandDto`, `DosageFormDto`, `DrugOptionDto`, `PatientTimelineItemDto`, `PrescriptionViewDto`, `PrescriptionItemViewDto`.
- `Validators/MedicalAndBillingValidators.cs`: `SaveVisitDtoValidator`, `PrescriptionItemInputDtoValidator`, `CreatePrescriptionDtoValidator`, `QuickAddCustomDrugDtoValidator`.

### Infrastructure Layer (`MediCare.Infrastructure`)
- `Persistence/Configurations/MedicalAndDrugsConfiguration.cs`: EF Core configurations for all 7 entities in this module.
- `Services/QuestPdfService.cs`: Implements `IPrescriptionPdfService` using `QuestPDF` (Community license) and `QRCoder`.

### Web Layer (`MediCare.Web`)
- `Areas/Doctor/Controllers/VisitController.cs`: Full visit workspace, prescription issuing, attachments, PDF/print, and drug AJAX endpoints.
- `Controllers/Api/DrugsApiController.cs`: REST API at `/api/drugs` (`brands`, `forms`, `options`, `custom`).
- `Areas/Doctor/Models/DoctorViewModels.cs`: `VisitWorkspaceVm`, `SavePrescriptionFormVm`, `FinishVisitFormVm`.
- `Areas/Reception/Controllers/DashboardController.cs`: `DownloadPrescription(int id)` action (cross-module read access to `IPrescriptionPdfService`).

---

## D. Detailed Code Explanation

### 1. `VisitService` (`MediCare.Application/Services/VisitService.cs`)
- **Dependencies**: `IUnitOfWork`.
- **`SaveVisitAsync(SaveVisitDto dto)`**:
  - Verifies `Appointment` exists (`KeyNotFoundException` otherwise).
  - Upserts `Visit` by `AppointmentId`: if none exists, creates a new `Visit` copying `PatientId` and `DoctorId` from `Appointment`; if it exists, updates `Diagnosis`, `Notes`, and `VoiceNotePath` (only overwriting `VoiceNotePath` when non-empty).
- **`CreatePrescriptionAsync(CreatePrescriptionDto dto)`**:
  - Verifies `Visit` exists.
  - Creates `Prescription` with child `PrescriptionItem` collection.
  - Queries distinct `BrandId`s for the prescribed `DrugId`s and increments `DrugBrand.UsageCount += 1` for each, then saves all changes in one `SaveChangesAsync()`.
- **`GetPatientTimelineAsync(int patientId)`**:
  - Queries `Visit`s for `patientId` with `AsNoTracking()`, eagerly loading `Doctor.User`, `Attachments`, and `Prescriptions.Items.Drug.DosageForm`, ordered descending by `CreatedAt`, projecting to `PatientTimelineItemDto`.
- **`SearchBrandsAsync(term, take)`**:
  - Filters `DrugBrands` where `NameEn`, `NameAr`, `SearchNameAr`, or `ActiveIngredient` contains `term`, ordered by `UsageCount` descending then `NameEn`.
- **`GetDrugsForBrandAndFormAsync(brandId, dosageFormId, doctorId)`**:
  - Returns non-custom drugs OR custom drugs where `DoctorId == null || DoctorId == doctorId`.
- **`QuickAddCustomDrugAsync(QuickAddCustomDrugDto dto)`**:
  - Looks up `DosageForm`, finds or creates `DrugBrand` by `NameEn`, computes `FullNameEn` and `FullNameAr`, manually computes `nextDrugId = Max(Id) + 1` (because `Drugs.Id` is configured with `ValueGeneratedNever()`), and inserts `Drug` with `IsCustom = true`.

### 2. `VisitController` (`MediCare.Web/Areas/Doctor/Controllers/VisitController.cs`)
- **`Index(int appointmentId)`**:
  - Loads `Appointment` with `Patient`, `Doctor.User`, `Service`, `Visit.Attachments`.
  - If status is `Pending`, `Confirmed`, or `CheckedIn`, calls `_appointmentService.StartVisitAsync(appointmentId)`.
  - Sets `ViewData["HideNavigation"] = appt.Status == AppointmentStatus.InProgress`.
  - Loads existing prescriptions, `GetPatientTimelineAsync`, and all `DosageForm`s.
- **`FinishVisit(FinishVisitFormVm model)`**:
  1. Saves `Visit` if one exists or diagnosis/notes/items were provided.
  2. Creates `Prescription` if `model.Items.Count > 0`.
  3. Calls `_appointmentService.CompleteVisitAsync(model.AppointmentId)`.
  4. Loads the latest `Prescription` for the appointment, renders PDF via `_pdfService.Render(latestRx, settings)`, and attempts WhatsApp delivery via `_whatsAppService.SendDocumentAsync`.
  5. Logs `"FinishVisit"` via `_auditService`.
  6. Redirects to `Print(latestRx.Id)` if a prescription exists, otherwise back to Doctor `Dashboard/Index`.

### 3. `QuestPdfService` (`MediCare.Infrastructure/Services/QuestPdfService.cs`)
- Generates an A4 RTL (`ContentFromRightToLeft()`) PDF using `Arial` font.
- Generates a QR code via `QRCoder` encoding `MEDICARE-RX-{Id}-P{PatientId}-D{DoctorId}-{IssuedAt:yyyyMMdd}`.
- If `Doctor.PrescriptionTemplatePath` exists on disk under `WebRootPath`, renders it as full-page background with `TemplateTopMm`, `TemplateBottomMm`, `TemplateSideMm` margins; otherwise renders a standard clinic header.
- Renders patient info, diagnosis/notes, medication table, and footer with QR code + optional doctor signature image.

---

## E. Database Explanation

| Table | Key Columns & Constraints | Relationships |
|---|---|---|
| `Visits` | `Id` (PK), `PatientId` (FK), `DoctorId` (FK), `AppointmentId` (FK, **unique**), `Diagnosis`, `Notes`, `VoiceNotePath` (max 1000), `CreatedAt` | 1:1 `Appointments` (`Restrict`); N:1 `Patients`, `Doctors` (`Restrict`); 1:N `Attachments`, `Prescriptions` |
| `Attachments` | `Id` (PK), `VisitId` (FK), `FileName` (max 255, req), `BlobUrl` (max 1000, req), `Kind` (int) | N:1 `Visits` (`Cascade` on delete) |
| `Prescriptions` | `Id` (PK), `VisitId` (FK), `DoctorId` (FK), `PatientId` (FK), `IssuedAt`, `Notes` (max 2000) | N:1 `Visits`, `Doctors`, `Patients` (`Restrict`); 1:N `PrescriptionItems` |
| `PrescriptionItems` | `Id` (PK), `PrescriptionId` (FK), `DrugId` (FK), `Dose` (max 200, req), `Frequency` (max 200, req), `DurationDays` (int), `Instructions` (max 500) | N:1 `Prescriptions` (`Cascade`); N:1 `Drugs` (`Restrict`) |
| `DosageForms` | `Id` (PK), `NameEn` (max 50, req), `NameAr` (max 50, req) | 1:N `Drugs` (`Restrict`) |
| `DrugBrands` | `Id` (PK), `NameEn` (max 250, req), `NameAr` (max 250), `SearchNameAr` (max 250), `ActiveIngredient`, `Company` (max 500), `Description` (max 500), `UsageCount` (int) | 1:N `Drugs` (`Restrict`) |
| `Drugs` | `Id` (PK, **ValueGeneratedNever**), `BrandId` (FK), `DosageFormId` (FK), `Concentration` (max 150), `FullNameEn` (max 500, req), `FullNameAr` (max 500), `Barcode` (max 100), `Price` (max 50), `IsCustom` (bool), `DoctorId` (FK?) | N:1 `DrugBrands`, `DosageForms` (`Restrict`); N:1 `Doctors` (`SetNull`) |

---

## F. API & Endpoint Documentation

| HTTP | Route | Purpose | Parameters / Body | Auth | Responses / Errors |
|---|---|---|---|---|---|
| `GET` | `/api/drugs/brands` | Search drug brands | `term` (query), `take` (1..50, default 20) | Anonymous | `200` JSON `List<DrugBrandDto>` |
| `GET` | `/api/drugs/forms` | Get dosage forms for a brand | `brandId` (query, req) | Anonymous | `200` JSON `List<DosageFormDto>` or `400` |
| `GET` | `/api/drugs/options` | Get drug concentrations/options | `brandId`, `dosageFormId`, `doctorId` (opt) | Anonymous | `200` JSON `List<DrugOptionDto>` or `400` |
| `POST` | `/api/drugs/custom` | Quick-add a custom drug | JSON `QuickAddCustomDrugDto` | `Doctor,Admin` | `200` JSON `DrugOptionDto` or `400` |
| `GET` | `/Doctor/Visit/Index` | Open consultation workspace | `appointmentId` (query) | `Doctor,Admin` | `200 View` or `404` |
| `POST` | `/Doctor/Visit/SaveVisit` | Save diagnosis/notes/voice note | `appointmentId`, `diagnosis`, `notes`, `voiceNoteFile` | `Doctor,Admin` | `302 Index` |
| `POST` | `/Doctor/Visit/SavePrescription` | Issue prescription without finishing | `SavePrescriptionFormVm` | `Doctor,Admin` | `302 Index` |
| `POST` | `/Doctor/Visit/FinishVisit` | Save, prescribe, complete, PDF, WhatsApp, audit | `FinishVisitFormVm` | `Doctor,Admin` | `302 Print/{id}` or `302 Doctor/Dashboard` |
| `POST` | `/Doctor/Visit/CancelVisit` | Cancel visit from doctor screen | `appointmentId`, `reason` | `Doctor,Admin` | `302 Doctor/Dashboard` or `302 Index` |
| `GET` | `/Doctor/Visit/PrescriptionPdf/{id}` | Download prescription PDF | `id` (route) | `Doctor,Admin` | `200 application/pdf` or `404` |
| `GET` | `/Doctor/Visit/Print/{id}` | Printable HTML view with QR | `id` (route) | `Doctor,Admin` | `200 View` or `404` |
| `POST` | `/Doctor/Visit/UploadAttachment` | Upload lab/radiology attachment | `appointmentId`, `kind`, `file` | `Doctor,Admin` | `302 Index` |
| `GET` | `/Doctor/Visit/SearchBrands` / `GetDosageForms` / `GetDrugs` | MVC JSON proxies for drug picker | Query params | `Doctor,Admin` | `200 JSON` |
| `POST` | `/Doctor/Visit/QuickAddCustomDrug` | MVC JSON proxy for custom drug | JSON `QuickAddCustomDrugDto` | `Doctor,Admin` | `200 JSON` or `400` |
| `GET` | `/Reception/Dashboard/DownloadPrescription/{id}` | Receptionist downloads patient PDF | `id` (route) | `Reception,Admin` | `200 application/pdf` or `404` |

---

## G. Real Execution Flow

### Scenario: Doctor Completes a Visit with a New Prescription
1. Doctor opens `GET /Doctor/Visit/Index?appointmentId=42`. `VisitController` loads the appointment and calls `IAppointmentService.StartVisitAsync(42)` if not already `InProgress`.
2. Doctor searches `"Augmentin"` via `GET /Doctor/Visit/SearchBrands?term=Augmentin`, picks dosage form (`GetDosageForms`), and selects concentration (`GetDrugs`).
3. Doctor enters diagnosis, notes, and medication items, then submits `POST /Doctor/Visit/FinishVisit`.
4. `VisitController.FinishVisit` calls `IVisitService.SaveVisitAsync` (creates/updates `Visits` row).
5. Controller calls `IVisitService.CreatePrescriptionAsync` (creates `Prescriptions` + `PrescriptionItems` rows and increments `DrugBrands.UsageCount`).
6. Controller calls `IAppointmentService.CompleteVisitAsync(42)` (transitions `InProgress -> Completed`, notifies SignalR).
7. Controller loads the prescription, calls `IPrescriptionPdfService.Render(latestRx, settings)` to build the A4 RTL PDF with QR code, and calls `IWhatsAppService.SendDocumentAsync(...)` (sends if 24h session is open, otherwise skips gracefully).
8. Controller logs `"FinishVisit"` via `IAuditService` and redirects to `/Doctor/Visit/Print/{rxId}`.

---

## H. Testing Guide

| Category | Test Case | Expected Result |
|---|---|---|
| **Positive** | `POST /Doctor/Visit/FinishVisit` with valid diagnosis and 2 drugs | `Visit` & `Prescription` saved, `DrugBrand.UsageCount` incremented, `Appointment.Status == Completed`, redirects to `Print`. |
| **Positive** | `GET /Doctor/Visit/PrescriptionPdf/{id}` on doctor with custom template | Returns valid PDF bytes (`%PDF-`) with custom margins applied. |
| **Negative** | `POST /Doctor/Visit/SavePrescription` with empty `Items` list | Sets `TempData["Error"]` (`"يرجى إضافة دواء واحد على الأقل للروشتة."`) and redirects without creating `Prescription`. |
| **Negative** | `POST /api/drugs/custom` with missing `BrandNameEn` or `DosageFormId <= 0` | Returns `400 BadRequest`. |
| **Validation** | `CreatePrescriptionDtoValidator` with `DurationDays = 0` or `400` | Validation fails (`InclusiveBetween(1, 365)`). |
| **Authorization** | `Reception` user requests `POST /api/drugs/custom` | Returns `403 Forbidden` (restricted to `Doctor,Admin`). |
| **Database** | Attempt to create two `Visit` rows for the same `AppointmentId` | Blocked by unique index `IX_Visits_AppointmentId`. |
