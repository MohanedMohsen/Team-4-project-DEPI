using FluentValidation;
using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Controllers;

public class PublicClinicController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAppointmentService _appointmentService;
    private readonly IValidator<PublicBookVm> _bookValidator;

    public PublicClinicController(
        IUnitOfWork unitOfWork,
        IAppointmentService appointmentService,
        IValidator<PublicBookVm> bookValidator)
    {
        _unitOfWork = unitOfWork;
        _appointmentService = appointmentService;
        _bookValidator = bookValidator;
    }

    [HttpGet("/clinic/{slug?}")]
    public async Task<IActionResult> Index(string? slug = null)
    {
        var settings = await _unitOfWork.Repository<ClinicSettings>().Query().AsNoTracking()
            .FirstOrDefaultAsync(c => slug == null || c.PublicSlug == slug)
            ?? await _unitOfWork.Repository<ClinicSettings>().Query().AsNoTracking().FirstAsync();

        var doctors = await _unitOfWork.Repository<Doctor>().Query()
            .AsNoTracking().Include(d => d.User).Where(d => d.IsPublic).ToListAsync();

        var completedCount = await _unitOfWork.Repository<Appointment>().CountAsync(a => a.Status == AppointmentStatus.Completed);
        var avgWait = doctors.Count > 0 ? (int)Math.Round(doctors.Average(d => d.AvgConsultMinutes)) : 15;

        return View(new PublicClinicLandingVm
        {
            Settings = settings,
            Services = (await _unitOfWork.Repository<Service>().FindAsync(s => s.IsActive)).ToList(),
            Doctors = doctors,
            CompletedVisitsCount = Math.Max(1240, completedCount + 1240),
            AvgWaitMinutes = avgWait
        });
    }

    [HttpGet("/book")]
    [HttpGet("/clinic/{slug}/book")]
    public async Task<IActionResult> Book(string? slug = null, int? doctorId = null, int? serviceId = null)
    {
        var settings = await _unitOfWork.Repository<ClinicSettings>().Query().AsNoTracking().FirstAsync();
        var doctors = await _unitOfWork.Repository<Doctor>().Query()
            .AsNoTracking().Include(d => d.User).Where(d => d.IsPublic).ToListAsync();
        var services = await _unitOfWork.Repository<Service>().Query()
            .AsNoTracking().Where(s => s.IsActive).ToListAsync();

        ViewBag.Settings = settings;
        ViewBag.Doctors = doctors;
        ViewBag.Services = services;

        return View(new PublicBookVm
        {
            DoctorId = doctorId ?? doctors.FirstOrDefault()?.Id ?? 0,
            ServiceId = serviceId ?? services.FirstOrDefault()?.Id ?? 0
        });
    }

    [HttpPost("/book")]
    [HttpPost("/clinic/{slug}/book")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(PublicBookVm model, string? slug = null)
    {
        ViewBag.Settings = await _unitOfWork.Repository<ClinicSettings>().Query().AsNoTracking().FirstAsync();
        ViewBag.Doctors = await _unitOfWork.Repository<Doctor>().Query()
            .AsNoTracking().Include(d => d.User).Where(d => d.IsPublic).ToListAsync();
        ViewBag.Services = await _unitOfWork.Repository<Service>().Query()
            .AsNoTracking().Where(s => s.IsActive).ToListAsync();

        var val = await _bookValidator.ValidateAsync(model);
        if (!val.IsValid)
        {
            foreach (var err in val.Errors) ModelState.AddModelError(err.PropertyName, err.ErrorMessage);
            return View(model);
        }

        try
        {
            var booked = await _appointmentService.BookAsync(new BookAppointmentDto
            {
                DoctorId = model.DoctorId,
                ServiceId = model.ServiceId,
                StartAt = model.StartAt,
                PatientName = model.PatientName,
                Phone = model.Phone,
                Source = BookingSource.Web,
                DepositMethod = model.DepositMethod,
                ForcePendingWebsiteVerification = true
            });

            return RedirectToAction(nameof(BookingConfirmation), new { id = booked.Id });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet("/booking/confirmation/{id}")]
    public async Task<IActionResult> BookingConfirmation(int id)
    {
        var appt = await _unitOfWork.Repository<Appointment>().Query()
            .AsNoTracking()
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Patient)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appt is null) return NotFound();

        var settings = await _unitOfWork.Repository<ClinicSettings>().Query().AsNoTracking().FirstAsync();
        ViewBag.Settings = settings;

        var waPhone = new string(settings.Phone.Where(char.IsDigit).ToArray());
        var prefilled = Uri.EscapeDataString($"تأكيد حجز {appt.VerificationCode}");
        ViewBag.WhatsAppVerifyUrl = $"https://wa.me/{waPhone}?text={prefilled}";

        return View(appt);
    }
}
