using MediCare.Domain.Constants;
using MediCare.Domain.Entities;
using MediCare.Domain.Interfaces;
using MediCare.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ServicesController : Controller
{
    private readonly IUnitOfWork _unitOfWork;

    public ServicesController(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async Task<IActionResult> Index()
    {
        var items = await _unitOfWork.Repository<Service>().GetAllAsync();
        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceVm model)
    {
        if (string.IsNullOrWhiteSpace(model.Name) || model.Price < 0 || model.Duration <= 0)
        {
            TempData["Error"] = "بيانات الخدمة غير مكتملة.";
            return RedirectToAction(nameof(Index));
        }

        await _unitOfWork.Repository<Service>().AddAsync(new Service
        {
            Name = model.Name.Trim(),
            Duration = model.Duration,
            Price = model.Price,
            IsActive = true
        });
        await _unitOfWork.SaveChangesAsync();
        TempData["Success"] = "تمت إضافة الخدمة بنجاح.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ServiceVm model)
    {
        var service = await _unitOfWork.Repository<Service>().GetByIdAsync(model.Id);
        if (service is null) return NotFound();

        service.Name = model.Name.Trim();
        service.Duration = model.Duration;
        service.Price = model.Price;
        await _unitOfWork.SaveChangesAsync();
        TempData["Success"] = "تم تحديث الخدمة.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var service = await _unitOfWork.Repository<Service>().GetByIdAsync(id);
        if (service is null) return NotFound();
        service.IsActive = !service.IsActive;
        await _unitOfWork.SaveChangesAsync();
        TempData["Success"] = service.IsActive ? "تم تفعيل الخدمة." : "تم إيقاف الخدمة.";
        return RedirectToAction(nameof(Index));
    }
}
