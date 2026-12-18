using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Controllers;

public class HomeController : Controller
{
    private readonly IUnitOfWork _unitOfWork;

    public HomeController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IActionResult> Index()
    {
        var settings = await _unitOfWork.Repository<ClinicSettings>().Query().AsNoTracking().FirstAsync();
        var doctors = await _unitOfWork.Repository<Doctor>().Query()
            .AsNoTracking().Include(d => d.User).Where(d => d.IsPublic).ToListAsync();
        var completedCount = await _unitOfWork.Repository<Appointment>().CountAsync(a => a.Status == AppointmentStatus.Completed);
        var avgWait = doctors.Count > 0 ? (int)Math.Round(doctors.Average(d => d.AvgConsultMinutes)) : 15;

        var vm = new PublicClinicLandingVm
        {
            Settings = settings,
            Services = (await _unitOfWork.Repository<Service>().FindAsync(s => s.IsActive)).ToList(),
            Doctors = doctors,
            CompletedVisitsCount = Math.Max(1240, completedCount + 1240),
            AvgWaitMinutes = avgWait
        };

        return View("~/Views/PublicClinic/Index.cshtml", vm);
    }
}
