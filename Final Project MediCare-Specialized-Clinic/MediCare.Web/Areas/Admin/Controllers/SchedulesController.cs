using MediCare.Domain.Constants;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using MediCare.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class SchedulesController : Controller
{
    private readonly IUnitOfWork _unitOfWork;

    public SchedulesController(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    [HttpGet]
    public async Task<IActionResult> WorkingHours(int? doctorId = null)
    {
        var doctors = await _unitOfWork.Repository<Domain.Entities.Doctor>().Query()
            .Include(d => d.User)
            .OrderBy(d => d.Id)
            .ToListAsync();
        ViewBag.Doctors = doctors;

        var selectedDoctorId = doctorId ?? doctors.FirstOrDefault()?.Id ?? 0;
        ViewBag.SelectedDoctorId = selectedDoctorId;

        var hours = await _unitOfWork.Repository<WorkingHour>().Query()
            .Include(w => w.Doctor).ThenInclude(d => d.User)
            .Where(w => selectedDoctorId == 0 || w.DoctorId == selectedDoctorId)
            .OrderBy(w => w.DayOfWeek)
            .ThenBy(w => w.StartTime)
            .ToListAsync();

        return View(hours);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddWorkingHour(WorkingHourVm model)
    {
        if (model.EndTime <= model.StartTime)
        {
            TempData["Error"] = "وقت الانتهاء يجب أن يكون بعد وقت البداية.";
            return RedirectToAction(nameof(WorkingHours), new { doctorId = model.DoctorId });
        }

        var candidate = new WorkingHour
        {
            DoctorId = model.DoctorId,
            DayOfWeek = model.DayOfWeek,
            StartTime = model.StartTime,
            EndTime = model.EndTime,
            BreakStart = model.BreakStart,
            BreakEnd = model.BreakEnd
        };

        var existing = await _unitOfWork.Repository<WorkingHour>()
            .FindAsync(w => w.DoctorId == model.DoctorId && w.DayOfWeek == model.DayOfWeek);

        if (existing.Any(w => w.Overlaps(candidate)))
        {
            TempData["Error"] = "يوجد تعارض مع فترة عمل مسجلة مسبقاً في نفس اليوم.";
            return RedirectToAction(nameof(WorkingHours), new { doctorId = model.DoctorId });
        }

        await _unitOfWork.Repository<WorkingHour>().AddAsync(candidate);
        await _unitOfWork.SaveChangesAsync();
        TempData["Success"] = "تمت إضافة فترة العمل بنجاح.";
        return RedirectToAction(nameof(WorkingHours), new { doctorId = model.DoctorId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteWorkingHour(int id, int doctorId)
    {
        var item = await _unitOfWork.Repository<WorkingHour>().GetByIdAsync(id);
        if (item is not null)
        {
            _unitOfWork.Repository<WorkingHour>().Remove(item);
            await _unitOfWork.SaveChangesAsync();
            TempData["Success"] = "تم حذف فترة العمل.";
        }
        return RedirectToAction(nameof(WorkingHours), new { doctorId });
    }

    [HttpGet]
    public async Task<IActionResult> Vacations()
    {
        ViewBag.Doctors = await _unitOfWork.Repository<Domain.Entities.Doctor>().Query().Include(d => d.User).ToListAsync();
        var items = await _unitOfWork.Repository<TimeOff>().Query()
            .Include(v => v.Doctor).ThenInclude(d => d.User)
            .OrderByDescending(v => v.FromDate)
            .ToListAsync();
        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVacation(TimeOffVm model)
    {
        if (model.ToDate < model.FromDate)
        {
            TempData["Error"] = "تاريخ نهاية الإجازة يجب أن يكون بعد البداية.";
            return RedirectToAction(nameof(Vacations));
        }

        var fromDt = model.FromDate.ToDateTime(TimeOnly.MinValue);
        var toDt = model.ToDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var conflicts = await _unitOfWork.Repository<Appointment>().Query()
            .Include(a => a.Patient)
            .Where(a => a.DoctorId == model.DoctorId
                        && a.StartAt >= fromDt
                        && a.StartAt < toDt
                        && a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.StartAt)
            .ToListAsync();

        if (conflicts.Count > 0 && !model.ForceCreate)
        {
            ViewBag.Doctors = await _unitOfWork.Repository<Domain.Entities.Doctor>().Query().Include(d => d.User).ToListAsync();
            ViewBag.Conflicts = conflicts;
            ViewBag.PendingTimeOff = model;
            var items = await _unitOfWork.Repository<TimeOff>().Query()
                .Include(v => v.Doctor).ThenInclude(d => d.User)
                .OrderByDescending(v => v.FromDate)
                .ToListAsync();
            return View("Vacations", items);
        }

        await _unitOfWork.Repository<TimeOff>().AddAsync(new TimeOff
        {
            DoctorId = model.DoctorId,
            FromDate = model.FromDate,
            ToDate = model.ToDate,
            Reason = model.Reason?.Trim() ?? "إجازة"
        });
        await _unitOfWork.SaveChangesAsync();

        TempData["Success"] = conflicts.Count > 0
            ? $"تم تسجيل الإجازة مع وجود {conflicts.Count} مواعيد متعارضة يلزم إبلاغ أصحابها."
            : "تم تسجيل الإجازة بنجاح.";
        return RedirectToAction(nameof(Vacations));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVacation(int id)
    {
        var item = await _unitOfWork.Repository<TimeOff>().GetByIdAsync(id);
        if (item is not null)
        {
            _unitOfWork.Repository<TimeOff>().Remove(item);
            await _unitOfWork.SaveChangesAsync();
            TempData["Success"] = "تم حذف الإجازة.";
        }
        return RedirectToAction(nameof(Vacations));
    }
}
