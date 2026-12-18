using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Domain.Constants;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using MediCare.Web.Areas.Doctor.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace MediCare.Web.Areas.Doctor.Controllers;

[Area("Doctor")]
[Authorize(Roles = $"{AppRoles.Doctor},{AppRoles.Admin}")]
public class VisitController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IVisitService _visitService;
    private readonly IAppointmentService _appointmentService;
    private readonly IPrescriptionPdfService _pdfService;
    private readonly IWhatsAppService _whatsAppService;
    private readonly IAuditService _auditService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public VisitController(
        IUnitOfWork unitOfWork,
        IVisitService visitService,
        IAppointmentService appointmentService,
        IPrescriptionPdfService pdfService,
        IWhatsAppService whatsAppService,
        IAuditService auditService,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env)
    {
        _unitOfWork = unitOfWork;
        _visitService = visitService;
        _appointmentService = appointmentService;
        _pdfService = pdfService;
        _whatsAppService = whatsAppService;
        _auditService = auditService;
        _userManager = userManager;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int appointmentId)
    {
        var appt = await _unitOfWork.Repository<Appointment>().Query()
            .Include(a => a.Patient)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Service)
            .Include(a => a.Visit).ThenInclude(v => v!.Attachments)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appt is null) return NotFound();

        if (appt.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed or AppointmentStatus.CheckedIn)
            await _appointmentService.StartVisitAsync(appointmentId);

        ViewData["HideNavigation"] = appt.Status == AppointmentStatus.InProgress;

        var prescriptions = appt.Visit is null
            ? new List<Prescription>()
            : await _unitOfWork.Repository<Prescription>().Query()
                .Include(p => p.Items).ThenInclude(i => i.Drug).ThenInclude(d => d.DosageForm)
                .Where(p => p.VisitId == appt.Visit.Id)
                .OrderByDescending(p => p.IssuedAt)
                .ToListAsync();

        var timeline = await _visitService.GetPatientTimelineAsync(appt.PatientId);
        var dosageForms = await _unitOfWork.Repository<DosageForm>().Query().AsNoTracking().OrderBy(f => f.NameAr).ToListAsync();

        return View(new VisitWorkspaceVm
        {
            Appointment = appt,
            Visit = appt.Visit,
            Prescriptions = prescriptions,
            Timeline = timeline,
            DosageForms = dosageForms
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveVisit(int appointmentId, string? diagnosis, string? notes, IFormFile? voiceNoteFile)
    {
        string? voicePath = null;
        if (voiceNoteFile is { Length: > 0 })
        {
            var dir = Path.Combine(_env.WebRootPath, "uploads", "voicenotes");
            Directory.CreateDirectory(dir);
            var safeName = $"{Guid.NewGuid():N}_{Path.GetFileName(voiceNoteFile.FileName)}";
            await using var stream = new FileStream(Path.Combine(dir, safeName), FileMode.Create);
            await voiceNoteFile.CopyToAsync(stream);
            voicePath = $"/uploads/voicenotes/{safeName}";
        }

        await _visitService.SaveVisitAsync(new SaveVisitDto
        {
            AppointmentId = appointmentId,
            Diagnosis = diagnosis,
            Notes = notes,
            VoiceNotePath = voicePath
        });

        TempData["Success"] = "تم حفظ بيانات الزيارة.";
        return RedirectToAction(nameof(Index), new { appointmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePrescription(SavePrescriptionFormVm model)
    {
        var visit = await _visitService.SaveVisitAsync(new SaveVisitDto
        {
            AppointmentId = model.AppointmentId,
            Diagnosis = model.Diagnosis,
            Notes = model.VisitNotes
        });

        if (model.Items.Count == 0)
        {
            TempData["Error"] = "يرجى إضافة دواء واحد على الأقل للروشتة.";
            return RedirectToAction(nameof(Index), new { appointmentId = model.AppointmentId });
        }

        await _visitService.CreatePrescriptionAsync(new CreatePrescriptionDto
        {
            VisitId = visit.Id,
            Notes = model.Notes,
            Items = model.Items
        });

        TempData["Success"] = "تم حفظ الروشتة الطبية بنجاح.";
        return RedirectToAction(nameof(Index), new { appointmentId = model.AppointmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FinishVisit(FinishVisitFormVm model)
    {
        var appt = await _unitOfWork.Repository<Appointment>().Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == model.AppointmentId);

        if (appt is null) return NotFound();

        var existingVisit = await _unitOfWork.Repository<Visit>()
            .FirstOrDefaultAsync(v => v.AppointmentId == model.AppointmentId);

        var hasVisitInputs = !string.IsNullOrWhiteSpace(model.Diagnosis) || !string.IsNullOrWhiteSpace(model.Notes);
        if (existingVisit is not null || hasVisitInputs || model.Items.Count > 0)
        {
            existingVisit = await _visitService.SaveVisitAsync(new SaveVisitDto
            {
                AppointmentId = model.AppointmentId,
                Diagnosis = model.Diagnosis,
                Notes = model.Notes
            });
        }

        if (model.Items.Count > 0 && existingVisit is not null)
        {
            await _visitService.CreatePrescriptionAsync(new CreatePrescriptionDto
            {
                VisitId = existingVisit.Id,
                Notes = model.PrescriptionNotes,
                Items = model.Items
            });
        }

        await _appointmentService.CompleteVisitAsync(model.AppointmentId);

        var latestRx = await _unitOfWork.Repository<Prescription>().Query()
            .AsNoTracking()
            .Include(p => p.Doctor).ThenInclude(d => d.User)
            .Include(p => p.Patient)
            .Include(p => p.Visit)
            .Include(p => p.Items).ThenInclude(i => i.Drug).ThenInclude(d => d.DosageForm)
            .Where(p => p.Visit.AppointmentId == model.AppointmentId)
            .OrderByDescending(p => p.IssuedAt)
            .FirstOrDefaultAsync();

        bool sentViaSession = false;
        if (latestRx is not null)
        {
            var settings = await _unitOfWork.Repository<ClinicSettings>().Query().AsNoTracking().FirstAsync();
            var pdfBytes = _pdfService.Render(latestRx, settings);
            var msgId = await _whatsAppService.SendDocumentAsync(
                latestRx.Patient.Phone,
                $"Prescription-{latestRx.Id}.pdf",
                pdfBytes,
                $"روشتة د. {latestRx.Doctor.User.FullName}",
                model.AppointmentId);

            sentViaSession = !string.IsNullOrWhiteSpace(msgId);
        }

        await _auditService.LogAsync(
            _userManager.GetUserId(User),
            "FinishVisit",
            nameof(Appointment),
            model.AppointmentId.ToString(),
            null,
            new { model.AppointmentId, sentViaSession, PrescriptionId = latestRx?.Id });

        if (latestRx is not null)
        {
            return RedirectToAction(nameof(Print), new { id = latestRx.Id });
        }

        TempData["Success"] = "تم إنهاء الكشف بنجاح.";
        return RedirectToAction("Index", "Dashboard", new
        {
            area = "Doctor",
            doctorId = appt.DoctorId,
            date = DateOnly.FromDateTime(appt.StartAt).ToString("yyyy-MM-dd")
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelVisit(int appointmentId, string? reason)
    {
        try
        {
            var appt = await _unitOfWork.Repository<Appointment>().Query()
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            var cancelReason = string.IsNullOrWhiteSpace(reason) ? "إلغاء الزيارة من شاشة الطبيب" : reason.Trim();
            await _appointmentService.CancelAsync(new CancelAppointmentDto
            {
                AppointmentId = appointmentId,
                CancelReason = cancelReason
            });
            await _auditService.LogAsync(
                _userManager.GetUserId(User),
                "CancelVisit",
                nameof(Appointment),
                appointmentId.ToString(),
                null,
                new { appointmentId, CancelReason = cancelReason });

            TempData["Success"] = "تم إلغاء الزيارة.";
            return RedirectToAction("Index", "Dashboard", new
            {
                area = "Doctor",
                doctorId = appt?.DoctorId,
                date = appt is null ? null : DateOnly.FromDateTime(appt.StartAt).ToString("yyyy-MM-dd")
            });
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { appointmentId });
        }
    }

    [HttpGet]
    public async Task<IActionResult> PrescriptionPdf(int id)
    {
        var rx = await LoadPrescriptionForPdfAsync(id);
        if (rx is null) return NotFound();

        var settings = await _unitOfWork.Repository<ClinicSettings>().Query().AsNoTracking().FirstAsync();
        var pdfBytes = _pdfService.Render(rx, settings);
        return File(pdfBytes, "application/pdf", $"Prescription-{rx.Id}.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> Print(int id)
    {
        var rx = await LoadPrescriptionForPdfAsync(id);
        if (rx is null) return NotFound();

        var settings = await _unitOfWork.Repository<ClinicSettings>().Query().AsNoTracking().FirstAsync();
        var verifyPayload = $"MEDICARE-RX-{rx.Id}-P{rx.PatientId}-D{rx.DoctorId}-{rx.IssuedAt:yyyyMMdd}";

        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(verifyPayload, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrData);

        ViewBag.Settings = settings;
        ViewBag.VerifyPayload = verifyPayload;
        ViewBag.QrBase64 = Convert.ToBase64String(qrCode.GetGraphic(6));
        return View(rx);
    }

    private async Task<Prescription?> LoadPrescriptionForPdfAsync(int id)
        => await _unitOfWork.Repository<Prescription>().Query()
            .AsNoTracking()
            .Include(p => p.Doctor).ThenInclude(d => d.User)
            .Include(p => p.Patient)
            .Include(p => p.Visit).ThenInclude(v => v.Appointment)
            .Include(p => p.Items).ThenInclude(i => i.Drug).ThenInclude(d => d.DosageForm)
            .FirstOrDefaultAsync(p => p.Id == id);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadAttachment(int appointmentId, AttachmentKind kind, IFormFile file)
    {
        if (file is { Length: > 0 })
        {
            var visit = await _unitOfWork.Repository<Visit>()
                .FirstOrDefaultAsync(v => v.AppointmentId == appointmentId)
                ?? await _visitService.SaveVisitAsync(new SaveVisitDto { AppointmentId = appointmentId });

            var dir = Path.Combine(_env.WebRootPath, "uploads", "attachments");
            Directory.CreateDirectory(dir);
            var safeName = $"{Guid.NewGuid():N}_{Path.GetFileName(file.FileName)}";
            await using var stream = new FileStream(Path.Combine(dir, safeName), FileMode.Create);
            await file.CopyToAsync(stream);

            await _visitService.AddAttachmentAsync(visit.Id, file.FileName, $"/uploads/attachments/{safeName}", kind);
            TempData["Success"] = "تم رفع المرفق الطبي.";
        }
        return RedirectToAction(nameof(Index), new { appointmentId });
    }

    [HttpGet]
    public async Task<IActionResult> SearchBrands(string term = "")
        => Json(await _visitService.SearchBrandsAsync(term, 20));

    [HttpGet]
    public async Task<IActionResult> GetDosageForms(int brandId)
        => Json(await _visitService.GetDosageFormsForBrandAsync(brandId));

    [HttpGet]
    public async Task<IActionResult> GetDrugs(int brandId, int dosageFormId, int doctorId)
        => Json(await _visitService.GetDrugsForBrandAndFormAsync(brandId, dosageFormId, doctorId));

    [HttpPost]
    public async Task<IActionResult> QuickAddCustomDrug([FromBody] QuickAddCustomDrugDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.BrandNameEn) || dto.DosageFormId <= 0)
            return BadRequest("بيانات الدواء غير مكتملة.");

        return Json(await _visitService.QuickAddCustomDrugAsync(dto));
    }
}
