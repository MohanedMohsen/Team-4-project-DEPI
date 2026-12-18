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

namespace MediCare.Web.Areas.Doctor.Controllers;

[Area("Doctor")]
[Authorize(Roles = $"{AppRoles.Doctor},{AppRoles.Admin}")]
public class DashboardController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAppointmentService _appointmentService;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(
        IUnitOfWork unitOfWork,
        IAppointmentService appointmentService,
        UserManager<ApplicationUser> userManager)
    {
        _unitOfWork = unitOfWork;
        _appointmentService = appointmentService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(int? doctorId = null, DateOnly? date = null, string? search = null)
    {
        var doctor = await ResolveDoctorAsync(doctorId);
        if (doctor is null)
        {
            TempData["Error"] = "لا يوجد ملف طبيب مرتبط بهذا الحساب.";
            return RedirectToAction("Index", "Home", new { area = "" });
        }

        await _appointmentService.ExpireStalePendingAsync();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var selectedDate = date ?? today;
        var dayStart = selectedDate.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var query = _unitOfWork.Repository<Appointment>().Query()
            .AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Service)
            .Where(a => a.DoctorId == doctor.Id && a.StartAt >= dayStart && a.StartAt < dayEnd);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            var normalized = Application.Common.PhoneNormalizer.NormalizeEgyptian(s);
            query = !string.IsNullOrEmpty(normalized) && normalized != "+"
                ? query.Where(a => a.Patient.FullName.Contains(s) || a.Patient.Phone.Contains(s) || a.Patient.Phone.Contains(normalized))
                : query.Where(a => a.Patient.FullName.Contains(s) || a.Patient.Phone.Contains(s));
        }

        var todayAppts = await query
            .Where(a => a.Status == AppointmentStatus.Confirmed
                        || a.Status == AppointmentStatus.CheckedIn
                        || a.Status == AppointmentStatus.InProgress)
            .OrderBy(a => a.CheckedInAt ?? a.StartAt)
            .ThenBy(a => a.StartAt)
            .ThenBy(a => a.Id)
            .ToListAsync();

        var todayCompleted = await query
            .Where(a => a.Status == AppointmentStatus.Completed)
            .OrderBy(a => a.StartAt)
            .ThenBy(a => a.Id)
            .ToListAsync();

        var completedCount = todayCompleted.Count;

        var todayStart = today.ToDateTime(TimeOnly.MinValue);
        var tomorrowStart = todayStart.AddDays(1);
        var monthStart = new DateTime(selectedDate.Year, selectedDate.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var monthStarts = await _unitOfWork.Repository<Appointment>().Query()
            .AsNoTracking()
            .Where(a => a.DoctorId == doctor.Id
                        && a.StartAt >= monthStart
                        && a.StartAt < monthEnd
                        && ((a.StartAt < todayStart && (a.Status == AppointmentStatus.Confirmed
                                                        || a.Status == AppointmentStatus.CheckedIn
                                                        || a.Status == AppointmentStatus.InProgress
                                                        || a.Status == AppointmentStatus.Completed))
                            || (a.StartAt >= todayStart && a.StartAt < tomorrowStart && (a.Status == AppointmentStatus.Confirmed
                                                                                         || a.Status == AppointmentStatus.CheckedIn
                                                                                         || a.Status == AppointmentStatus.InProgress))
                            || (a.StartAt >= tomorrowStart && a.Status == AppointmentStatus.Confirmed)))
            .Select(a => a.StartAt)
            .ToListAsync();

        var countsByDate = monthStarts
            .GroupBy(dt => dt.ToString("yyyy-MM-dd"))
            .ToDictionary(g => g.Key, g => g.Count());

        ViewBag.Search = search;

        return View(new DoctorDashboardVm
        {
            Doctor = doctor,
            SelectedDate = selectedDate,
            TodayAppointments = todayAppts,
            TodayCompletedAppointments = todayCompleted,
            CheckedInCount = todayAppts.Count(a => a.Status == AppointmentStatus.CheckedIn),
            CompletedCount = completedCount,
            AppointmentCountsByDate = countsByDate
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAppointmentDates(int doctorId, int year, int month)
    {
        await _appointmentService.ExpireStalePendingAsync();

        var todayStart = DateTime.Today;
        var tomorrowStart = todayStart.AddDays(1);
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1);
        var dates = await _unitOfWork.Repository<Appointment>().Query()
            .AsNoTracking()
            .Where(a => a.DoctorId == doctorId
                        && a.StartAt >= start
                        && a.StartAt < end
                        && ((a.StartAt < todayStart && (a.Status == AppointmentStatus.Confirmed
                                                        || a.Status == AppointmentStatus.CheckedIn
                                                        || a.Status == AppointmentStatus.InProgress
                                                        || a.Status == AppointmentStatus.Completed))
                            || (a.StartAt >= todayStart && a.StartAt < tomorrowStart && (a.Status == AppointmentStatus.Confirmed
                                                                                         || a.Status == AppointmentStatus.CheckedIn
                                                                                         || a.Status == AppointmentStatus.InProgress))
                            || (a.StartAt >= tomorrowStart && a.Status == AppointmentStatus.Confirmed)))
            .Select(a => a.StartAt)
            .ToListAsync();

        var result = dates
            .GroupBy(dt => dt.ToString("yyyy-MM-dd"))
            .ToDictionary(g => g.Key, g => g.Count());

        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartVisit(int appointmentId, DateOnly? returnDate = null)
    {
        try
        {
            await _appointmentService.StartVisitAsync(appointmentId);
            return RedirectToAction("Index", "Visit", new { area = "Doctor", appointmentId });
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index), new { date = returnDate?.ToString("yyyy-MM-dd") });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Schedule(int? doctorId = null)
    {
        var doctor = await ResolveDoctorAsync(doctorId);
        if (doctor is null) return NotFound();

        ViewBag.Doctor = doctor;
        ViewBag.WorkingHours = await _unitOfWork.Repository<WorkingHour>().Query()
            .Where(w => w.DoctorId == doctor.Id)
            .OrderBy(w => w.DayOfWeek).ThenBy(w => w.StartTime)
            .ToListAsync();
        ViewBag.TimeOffs = await _unitOfWork.Repository<TimeOff>().Query()
            .Where(v => v.DoctorId == doctor.Id)
            .OrderByDescending(v => v.FromDate)
            .ToListAsync();

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddWorkingHour(int doctorId, int dayOfWeek, TimeOnly startTime, TimeOnly endTime)
    {
        if (endTime <= startTime)
        {
            TempData["Error"] = "وقت الانتهاء يجب أن يكون بعد البداية.";
            return RedirectToAction(nameof(Schedule), new { doctorId });
        }

        var candidate = new WorkingHour { DoctorId = doctorId, DayOfWeek = dayOfWeek, StartTime = startTime, EndTime = endTime };
        var existing = await _unitOfWork.Repository<WorkingHour>().FindAsync(w => w.DoctorId == doctorId && w.DayOfWeek == dayOfWeek);
        if (existing.Any(w => w.Overlaps(candidate)))
        {
            TempData["Error"] = "تعارض مع فترة عمل موجودة.";
            return RedirectToAction(nameof(Schedule), new { doctorId });
        }

        await _unitOfWork.Repository<WorkingHour>().AddAsync(candidate);
        await _unitOfWork.SaveChangesAsync();
        TempData["Success"] = "تمت إضافة موعد العمل.";
        return RedirectToAction(nameof(Schedule), new { doctorId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTimeOff(int doctorId, DateOnly fromDate, DateOnly toDate, string reason)
    {
        if (toDate < fromDate)
        {
            TempData["Error"] = "تاريخ النهاية غير صحيح.";
            return RedirectToAction(nameof(Schedule), new { doctorId });
        }

        await _unitOfWork.Repository<TimeOff>().AddAsync(new TimeOff
        {
            DoctorId = doctorId,
            FromDate = fromDate,
            ToDate = toDate,
            Reason = reason ?? "إجازة"
        });
        await _unitOfWork.SaveChangesAsync();
        TempData["Success"] = "تم تسجيل الإجازة.";
        return RedirectToAction(nameof(Schedule), new { doctorId });
    }

    [HttpGet]
    public async Task<IActionResult> Patients(int? doctorId = null, string? search = null)
    {
        var doctor = await ResolveDoctorAsync(doctorId);
        if (doctor is null) return NotFound();

        var query = _unitOfWork.Repository<Appointment>().Query()
            .AsNoTracking()
            .Where(a => a.DoctorId == doctor.Id)
            .Select(a => a.Patient)
            .Distinct();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            var normalized = Application.Common.PhoneNormalizer.NormalizeEgyptian(s);
            query = !string.IsNullOrEmpty(normalized) && normalized != "+"
                ? query.Where(p => p.FullName.Contains(s) || p.Phone.Contains(s) || p.Phone.Contains(normalized))
                : query.Where(p => p.FullName.Contains(s) || p.Phone.Contains(s));
        }

        ViewBag.Search = search;
        var patients = await query
            .OrderBy(p => p.FullName)
            .ThenBy(p => p.Phone)
            .Take(100)
            .ToListAsync();

        return View(patients);
    }

    [HttpGet]
    public async Task<IActionResult> PatientDetails(int id)
    {
        var patient = await _unitOfWork.Repository<Patient>().Query()
            .AsNoTracking()
            .Include(p => p.Appointments).ThenInclude(a => a.Doctor).ThenInclude(d => d.User)
            .Include(p => p.Appointments).ThenInclude(a => a.Service)
            .Include(p => p.Prescriptions).ThenInclude(rx => rx.Doctor).ThenInclude(d => d.User)
            .Include(p => p.Prescriptions).ThenInclude(rx => rx.Visit)
            .Include(p => p.Prescriptions).ThenInclude(rx => rx.Items)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (patient is null) return NotFound();
        return View(patient);
    }

    private async Task<Domain.Entities.Doctor?> ResolveDoctorAsync(int? doctorId)
    {
        if (doctorId.HasValue)
        {
            return await _unitOfWork.Repository<Domain.Entities.Doctor>().Query()
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == doctorId.Value);
        }

        var userId = _userManager.GetUserId(User);
        var doctor = await _unitOfWork.Repository<Domain.Entities.Doctor>().Query()
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (doctor is null && User.IsInRole(AppRoles.Admin))
        {
            doctor = await _unitOfWork.Repository<Domain.Entities.Doctor>().Query()
                .Include(d => d.User)
                .FirstOrDefaultAsync();
        }

        return doctor;
    }
}
