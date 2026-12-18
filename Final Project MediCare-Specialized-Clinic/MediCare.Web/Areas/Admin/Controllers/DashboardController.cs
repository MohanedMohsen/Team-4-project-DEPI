using MediCare.Domain.Constants;
using MediCare.Domain.Entities;
using MediCare.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class DashboardController : Controller
{
    private readonly IUnitOfWork _unitOfWork;

    public DashboardController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var dayStart = DateTime.Today;
        var dayEnd = dayStart.AddDays(1);

        ViewBag.DoctorsCount = await _unitOfWork.Repository<Domain.Entities.Doctor>().CountAsync(cancellationToken: cancellationToken);
        ViewBag.ServicesCount = await _unitOfWork.Repository<Service>().CountAsync(s => s.IsActive, cancellationToken);
        ViewBag.TodayBookingsCount = await _unitOfWork.Repository<Appointment>()
            .Query()
            .AsNoTracking()
            .CountAsync(a => a.StartAt >= dayStart && a.StartAt < dayEnd, cancellationToken);

        return View();
    }
}
