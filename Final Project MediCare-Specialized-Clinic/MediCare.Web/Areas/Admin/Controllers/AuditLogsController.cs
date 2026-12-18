using MediCare.Domain.Constants;
using MediCare.Domain.Entities;
using MediCare.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class AuditLogsController : Controller
{
    private readonly IUnitOfWork _unitOfWork;

    public AuditLogsController(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async Task<IActionResult> Index(string? entity = null)
    {
        var query = _unitOfWork.Repository<AuditLog>().Query()
            .AsNoTracking()
            .Include(a => a.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(entity))
            query = query.Where(a => a.Entity.Contains(entity.Trim()));

        ViewBag.EntityFilter = entity;
        var logs = await query.OrderByDescending(a => a.At).Take(150).ToListAsync();
        return View(logs);
    }
}
