using FluentValidation;
using MediCare.Application.Common;
using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Domain.Constants;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using MediCare.Web.Areas.Reception.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Areas.Reception.Controllers;

[Area("Reception")]
[Authorize(Roles = $"{AppRoles.Reception},{AppRoles.Admin}")]
public class DashboardController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAppointmentService _appointmentService;
    private readonly IBillingService _billingService;
    private readonly IPrescriptionPdfService _pdfService;
    private readonly IAuditService _auditService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IValidator<QuickBookVm> _quickBookValidator;
    private readonly IWebHostEnvironment _env;

    public DashboardController(
        IUnitOfWork unitOfWork,
        IAppointmentService appointmentService,
        IBillingService billingService,
        IPrescriptionPdfService pdfService,
        IAuditService auditService,
        UserManager<ApplicationUser> userManager,
        IValidator<QuickBookVm> quickBookValidator,
        IWebHostEnvironment env)
    {
        _unitOfWork = unitOfWork;
        _appointmentService = appointmentService;
        _billingService = billingService;
        _pdfService = pdfService;
        _auditService = auditService;
        _userManager = userManager;
        _quickBookValidator = quickBookValidator;
        _env = env;
    }

    public async Task<IActionResult> Index(DateOnly? date = null, int? doctorId = null)
    {
        var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        ViewBag.SelectedDate = selectedDate;
        ViewBag.SelectedDoctorId = doctorId;
        ViewBag.Doctors = await _unitOfWork.Repository<Domain.Entities.Doctor>().Query()
            .AsNoTracking().Include(d => d.User).ToListAsync();
        ViewBag.Settings = await _unitOfWork.Repository<ClinicSettings>().Query().AsNoTracking().FirstAsync();

        var summary = await _appointmentService.GetReceptionTodayBoardAsync(selectedDate, doctorId);
        return View(summary);
    }

    [HttpGet]
    public async Task<IActionResult> GetBoardPartial(DateOnly? date = null, int? doctorId = null)
    {
        var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        ViewBag.SelectedDate = selectedDate;
        ViewBag.SelectedDoctorId = doctorId;
        var summary = await _appointmentService.GetReceptionTodayBoardAsync(selectedDate, doctorId);
        return PartialView("_TodayBoardRows", summary.Items);
    }

    [HttpGet]
    public async Task<IActionResult> GetPendingBoardPartial(DateOnly? date = null, int? doctorId = null)
    {
        var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        ViewBag.SelectedDate = selectedDate;
        ViewBag.SelectedDoctorId = doctorId;
        var summary = await _appointmentService.GetReceptionTodayBoardAsync(selectedDate, doctorId);
        return PartialView("_PendingBoardRows", summary.PendingItems);
    }

    [HttpGet]
    public async Task<IActionResult> GetDayCounters(DateOnly? date = null, int? doctorId = null)
    {
        var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        var summary = await _appointmentService.GetReceptionTodayBoardAsync(selectedDate, doctorId);
        return Json(new
        {
            todayBookings = summary.TodayBookings,
            checkedInCount = summary.CheckedInCount,
            remainingCount = summary.RemainingCount,
            pendingCount = summary.PendingCount,
            moneyCollectedToday = summary.MoneyCollectedToday.ToString("N0")
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmAppointment(int appointmentId, DateOnly? returnDate = null, int? returnDoctorId = null)
    {
        try
        {
            await _appointmentService.ConfirmAsync(appointmentId);
            await _auditService.LogAsync(_userManager.GetUserId(User), "ConfirmAppointment", nameof(Appointment), appointmentId.ToString());
            TempData["Success"] = "تم تأكيد الحجز وإضافته لقائمة الطبيب.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToBoard(returnDate, returnDoctorId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(int appointmentId, DateOnly? returnDate = null, int? returnDoctorId = null)
    {
        try
        {
            await _appointmentService.CheckInAsync(appointmentId);
            await _auditService.LogAsync(_userManager.GetUserId(User), "CheckIn", nameof(Appointment), appointmentId.ToString());
            var pos = await _appointmentService.GetQueuePositionAsync(appointmentId);
            TempData["Success"] = pos.HasValue
                ? $"تم تسجيل وصول المريض بنجاح — الترتيب في الطابور #{pos.Value}"
                : "تم تسجيل وصول المريض بنجاح.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToBoard(returnDate, returnDoctorId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmDeposit(int appointmentId, PaymentMethod method, DateOnly? returnDate = null, int? returnDoctorId = null)
    {
        try
        {
            await _appointmentService.ConfirmDepositAsync(appointmentId, method);
            await _auditService.LogAsync(_userManager.GetUserId(User), "ConfirmDeposit", nameof(Appointment), appointmentId.ToString(), null, new { Method = method.ToString() });
            TempData["Success"] = "تم تأكيد العربون وتأكيد الموعد.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToBoard(returnDate, returnDoctorId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WaiveDeposit(int appointmentId, DateOnly? returnDate = null, int? returnDoctorId = null)
    {
        try
        {
            var userId = _userManager.GetUserId(User) ?? string.Empty;
            await _appointmentService.WaiveDepositAsync(appointmentId, userId);
            await _auditService.LogAsync(userId, "WaiveDeposit", nameof(Appointment), appointmentId.ToString());
            TempData["Success"] = "تم إعفاء الموعد من العربون وتأكيده.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToBoard(returnDate, returnDoctorId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelAppointment(int appointmentId, string? reason, DateOnly? returnDate = null, int? returnDoctorId = null)
    {
        try
        {
            var cancelReason = reason ?? "إلغاء من الاستقبال";
            await _appointmentService.CancelAsync(new CancelAppointmentDto
            {
                AppointmentId = appointmentId,
                CancelReason = cancelReason
            });
            await _auditService.LogAsync(_userManager.GetUserId(User), "CancelAppointment", nameof(Appointment), appointmentId.ToString(), null, new { CancelReason = cancelReason });
            TempData["Success"] = "تم إلغاء الموعد.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToBoard(returnDate, returnDoctorId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordPayment(int appointmentId, decimal amount, PaymentMethod method, string? note = null, DateOnly? returnDate = null, int? returnDoctorId = null)
    {
        if (appointmentId <= 0 || amount <= 0)
        {
            TempData["Error"] = "يرجى تحديد الموعد والمبلغ بشكل صحيح.";
            return RedirectToBoard(returnDate, returnDoctorId);
        }

        try
        {
            var invoice = await _billingService.RecordPaymentAsync(new RecordPaymentDto
            {
                AppointmentId = appointmentId,
                Amount = amount,
                Method = method,
                Note = note
            });

            await _auditService.LogAsync(
                _userManager.GetUserId(User),
                "RecordPayment",
                nameof(Invoice),
                invoice.Id.ToString(),
                null,
                new { appointmentId, invoice.Id, amount, invoice.Paid, invoice.Remaining, Method = method.ToString(), note });

            TempData["Success"] = $"تم تحصيل {amount:N0} ج.م بنجاح.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToBoard(returnDate, returnDoctorId);
    }

    private IActionResult RedirectToBoard(DateOnly? returnDate, int? returnDoctorId)
        => RedirectToAction(nameof(Index), new
        {
            date = returnDate?.ToString("yyyy-MM-dd"),
            doctorId = returnDoctorId
        });

    [HttpGet]
    public async Task<IActionResult> QuickBook(int? doctorId = null, DateOnly? date = null, int? serviceId = null)
    {
        var doctors = await _unitOfWork.Repository<Domain.Entities.Doctor>().Query()
            .Include(d => d.User)
            .OrderBy(d => d.Id)
            .ToListAsync();
        var services = (await _unitOfWork.Repository<Service>().FindAsync(s => s.IsActive))
            .OrderBy(s => s.Id)
            .ToList();

        ViewBag.Doctors = doctors;
        ViewBag.Services = services;
        ViewBag.IsPostBack = false;

        var selectedDoctorId = doctorId ?? doctors.FirstOrDefault()?.Id ?? 0;
        var selectedService = services.FirstOrDefault(s => s.Id == serviceId) ?? services.FirstOrDefault();
        var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        var suggestion = selectedDoctorId > 0
            ? await _appointmentService.GetSuggestedStartDetailsAsync(selectedDoctorId, selectedDate, selectedService?.Id)
            : new SuggestedStartResultDto(null, false, false, "يرجى اختيار الطبيب أولاً.");

        ViewBag.HasWorkingHours = suggestion.HasWorkingHours;
        ViewBag.InitialSuggestionMessage = suggestion.Message;

        return View(new QuickBookVm
        {
            DoctorId = selectedDoctorId,
            ServiceId = selectedService?.Id ?? 0,
            SelectedDate = selectedDate,
            StartAt = suggestion.SuggestedStart,
            Amount = selectedService?.Price ?? 0m,
            Method = PaymentMethod.Cash
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickBook(QuickBookVm model)
    {
        var doctors = await _unitOfWork.Repository<Domain.Entities.Doctor>().Query()
            .Include(d => d.User)
            .OrderBy(d => d.Id)
            .ToListAsync();
        var services = (await _unitOfWork.Repository<Service>().FindAsync(s => s.IsActive))
            .OrderBy(s => s.Id)
            .ToList();

        ViewBag.Doctors = doctors;
        ViewBag.Services = services;
        ViewBag.IsPostBack = true;

        if (model.StartAt.HasValue)
            model.SelectedDate = DateOnly.FromDateTime(model.StartAt.Value);

        var val = await _quickBookValidator.ValidateAsync(model);
        if (!val.IsValid)
        {
            foreach (var err in val.Errors) ModelState.AddModelError(err.PropertyName, err.ErrorMessage);
            return View(model);
        }

        var selectedService = services.FirstOrDefault(s => s.Id == model.ServiceId);
        if (selectedService is null)
        {
            ModelState.AddModelError(nameof(model.ServiceId), "الخدمة المختارة غير موجودة.");
            return View(model);
        }

        if (selectedService.Price > 0 && model.Amount <= 0)
        {
            ModelState.AddModelError(nameof(model.Amount), "يجب إدخال المبلغ المدفوع لهذه الزيارة.");
            return View(model);
        }

        if (model.Amount > selectedService.Price)
        {
            ModelState.AddModelError(nameof(model.Amount), $"المبلغ المدفوع لا يمكن أن يتجاوز سعر الخدمة ({selectedService.Price:0.##} ج.م).");
            return View(model);
        }

        try
        {
            var booked = await _appointmentService.BookAsync(new BookAppointmentDto
            {
                DoctorId = model.DoctorId,
                ServiceId = model.ServiceId,
                StartAt = model.StartAt!.Value,
                Source = BookingSource.Reception,
                PatientName = model.PatientName,
                Phone = model.Phone,
                Age = model.Age,
                Gender = model.Gender,
                ChronicConditions = model.ChronicConditions,
                BloodPressureSystolic = model.BloodPressureSystolic,
                BloodPressureDiastolic = model.BloodPressureDiastolic,
                BloodSugar = model.BloodSugar,
                TemperatureC = model.TemperatureC,
                AutoConfirmReception = true,
                PaidAmount = model.Amount,
                PaymentMethod = model.Method,
                PaymentNote = model.Note
            });

            if (model.ImmediateCheckIn)
                await _appointmentService.CheckInAsync(booked.Id);

            await _auditService.LogAsync(
                _userManager.GetUserId(User),
                "CreateReceptionVisit",
                nameof(Appointment),
                booked.Id.ToString(),
                null,
                new
                {
                    booked.Id,
                    booked.DoctorId,
                    booked.ServiceId,
                    booked.StartAt,
                    booked.PatientName,
                    booked.PatientPhone,
                    booked.InvoiceId,
                    Total = booked.InvoiceTotal,
                    Paid = booked.InvoicePaid,
                    Remaining = booked.InvoiceRemaining,
                    Method = model.Method.ToString(),
                    Note = model.Note,
                    model.ImmediateCheckIn
                });

            var paySummary = booked.InvoiceRemaining <= 0
                ? $"تم تحصيل كامل المبلغ ({booked.InvoicePaid:N0} ج.م)"
                : $"تم تحصيل {booked.InvoicePaid:N0} ج.م والمتبقي {booked.InvoiceRemaining:N0} ج.م";

            TempData["Success"] = model.ImmediateCheckIn
                ? $"تم الحجز وتسجيل الوصول بنجاح — {paySummary}."
                : $"تم تسجيل الحجز بنجاح — {paySummary}.";

            return RedirectToAction(nameof(Index), new
            {
                date = DateOnly.FromDateTime(booked.StartAt).ToString("yyyy-MM-dd")
            });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetSlots(int doctorId, DateOnly date, int? serviceId)
    {
        var slots = await _appointmentService.GetSlotsAsync(doctorId, date, serviceId);
        return Json(slots.Select(s => new
        {
            startAt = s.StartAt.ToString("yyyy-MM-ddTHH:mm"),
            label = ArabicTimeFormatter.FormatTime(s.StartAt),
            s.IsAvailable
        }));
    }

    [HttpGet]
    public async Task<IActionResult> GetSuggestedStart(int doctorId, DateOnly date, int? serviceId)
    {
        var details = await _appointmentService.GetSuggestedStartDetailsAsync(doctorId, date, serviceId);
        return Json(new
        {
            suggestedStart = details.SuggestedStart?.ToString("yyyy-MM-ddTHH:mm"),
            label = details.SuggestedStart.HasValue ? ArabicTimeFormatter.FormatTime(details.SuggestedStart.Value) : null,
            hasWorkingHours = details.HasWorkingHours,
            isOnTimeOff = details.IsOnTimeOff,
            message = details.Message
        });
    }

    [HttpGet]
    public async Task<IActionResult> LookupPatientByPhone(string phone)
    {
        if (!PhoneNormalizer.IsValidEgyptian(phone))
            return Json(new { found = false, patients = Array.Empty<object>() });

        var normalized = PhoneNormalizer.NormalizeEgyptian(phone);
        var patients = await _unitOfWork.Repository<Domain.Entities.Patient>().Query()
            .AsNoTracking()
            .Where(p => p.Phone == normalized)
            .OrderBy(p => p.FullName)
            .Select(p => new
            {
                id = p.Id,
                fullName = p.FullName,
                phone = p.Phone,
                age = p.Age,
                gender = p.Gender,
                chronicConditions = p.ChronicConditions,
                isPhoneVerified = p.IsPhoneVerified
            })
            .ToListAsync();

        return Json(new
        {
            found = patients.Count > 0,
            patients
        });
    }

    [HttpGet]
    public async Task<IActionResult> SearchPatients(string term)
    {
        var s = term?.Trim() ?? string.Empty;
        if (s.Length < 2)
            return Json(Array.Empty<object>());

        var normalized = PhoneNormalizer.NormalizeEgyptian(s);
        var query = _unitOfWork.Repository<Domain.Entities.Patient>().Query().AsNoTracking();
        query = !string.IsNullOrEmpty(normalized) && normalized != "+"
            ? query.Where(p => p.FullName.Contains(s) || p.Phone.Contains(s) || p.Phone.Contains(normalized))
            : query.Where(p => p.FullName.Contains(s) || p.Phone.Contains(s));

        var patients = await query
            .OrderBy(p => p.FullName)
            .ThenBy(p => p.Phone)
            .Take(15)
            .Select(p => new
            {
                id = p.Id,
                fullName = p.FullName,
                phone = p.Phone,
                age = p.Age,
                gender = p.Gender,
                chronicConditions = p.ChronicConditions,
                isPhoneVerified = p.IsPhoneVerified
            })
            .ToListAsync();

        return Json(patients);
    }

    [HttpGet]
    public async Task<IActionResult> Patients(string? search = null)
    {
        var query = _unitOfWork.Repository<Domain.Entities.Patient>().Query().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            var normalized = PhoneNormalizer.NormalizeEgyptian(s);
            query = !string.IsNullOrEmpty(normalized) && normalized != "+"
                ? query.Where(p => p.FullName.Contains(s) || p.Phone.Contains(s) || p.Phone.Contains(normalized))
                : query.Where(p => p.FullName.Contains(s) || p.Phone.Contains(s));
        }

        ViewBag.Search = search;
        var list = await query.OrderBy(p => p.FullName).ThenBy(p => p.Phone).Take(100).ToListAsync();
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> PatientDetails(int id)
    {
        var patient = await _unitOfWork.Repository<Domain.Entities.Patient>().Query()
            .AsNoTracking()
            .Include(p => p.Appointments).ThenInclude(a => a.Doctor).ThenInclude(d => d.User)
            .Include(p => p.Appointments).ThenInclude(a => a.Service)
            .Include(p => p.Invoices)
            .Include(p => p.Prescriptions).ThenInclude(rx => rx.Doctor).ThenInclude(d => d.User)
            .Include(p => p.Prescriptions).ThenInclude(rx => rx.Visit)
            .Include(p => p.Prescriptions).ThenInclude(rx => rx.Items)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (patient is null) return NotFound();
        return View(patient);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadPrescription(int id)
    {
        var rx = await _unitOfWork.Repository<Prescription>().Query()
            .AsNoTracking()
            .Include(p => p.Doctor).ThenInclude(d => d.User)
            .Include(p => p.Patient)
            .Include(p => p.Visit)
            .Include(p => p.Items).ThenInclude(i => i.Drug).ThenInclude(d => d.DosageForm)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (rx is null) return NotFound();

        var settings = await _unitOfWork.Repository<ClinicSettings>().Query().AsNoTracking().FirstAsync();
        var pdfBytes = _pdfService.Render(rx, settings);
        return File(pdfBytes, "application/pdf", $"Prescription-{rx.Id}.pdf");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePatient(EditPatientVm model)
    {
        var patient = await _unitOfWork.Repository<Domain.Entities.Patient>().GetByIdAsync(model.Id);
        if (patient is null) return NotFound();

        if (model.Age is < 0 or > 120)
        {
            TempData["Error"] = "السن يجب أن يكون بين 0 و 120.";
            return RedirectToAction(nameof(PatientDetails), new { id = model.Id });
        }

        var normalizedPhone = PhoneNormalizer.NormalizeEgyptian(model.Phone);
        patient.FullName = model.FullName.Trim();
        patient.Phone = normalizedPhone;
        patient.Age = model.Age;
        patient.Gender = string.IsNullOrWhiteSpace(model.Gender) ? null : model.Gender.Trim();
        patient.BloodType = model.BloodType;
        patient.ChronicConditions = string.IsNullOrWhiteSpace(model.ChronicConditions) ? null : model.ChronicConditions.Trim();

        if (!patient.IsPhoneVerified)
        {
            var phoneVerified = await _unitOfWork.Repository<Domain.Entities.Patient>().Query()
                .AnyAsync(p => p.Phone == normalizedPhone && p.IsPhoneVerified);
            if (phoneVerified)
                patient.IsPhoneVerified = true;
        }

        await _unitOfWork.SaveChangesAsync();

        TempData["Success"] = "تم تحديث بيانات المريض.";
        return RedirectToAction(nameof(PatientDetails), new { id = model.Id });
    }
}
