using FluentValidation;
using MediCare.Application.Interfaces;
using MediCare.Domain.Constants;
using MediCare.Domain.Entities;
using MediCare.Domain.Interfaces;
using MediCare.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class SettingsController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IWebHostEnvironment _env;
    private readonly IAuditService _auditService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IValidator<ClinicSettingsVm> _validator;

    public SettingsController(
        IUnitOfWork unitOfWork,
        IWebHostEnvironment env,
        IAuditService auditService,
        UserManager<ApplicationUser> userManager,
        IValidator<ClinicSettingsVm> validator)
    {
        _unitOfWork = unitOfWork;
        _env = env;
        _auditService = auditService;
        _userManager = userManager;
        _validator = validator;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var settings = await _unitOfWork.Repository<ClinicSettings>().Query().FirstOrDefaultAsync();
        if (settings is null) return NotFound();

        return View(new ClinicSettingsVm
        {
            Id = settings.Id,
            ClinicName = settings.ClinicName,
            Address = settings.Address,
            Phone = settings.Phone,
            WhatsAppPhoneNumberId = settings.WhatsAppPhoneNumberId,
            DepositEnabled = settings.DepositEnabled,
            DepositPercent = settings.DepositPercent,
            CashInstructions = settings.CashInstructions,
            VodafoneCashInstructions = settings.VodafoneCashInstructions,
            InstaPayInstructions = settings.InstaPayInstructions,
            BankTransferInstructions = settings.BankTransferInstructions,
            CancelWindowHours = settings.CancelWindowHours,
            PendingExpiryMinutes = settings.PendingExpiryMinutes,
            PublicSlug = settings.PublicSlug,
            SeoTitle = settings.SeoTitle
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ClinicSettingsVm model)
    {
        var val = await _validator.ValidateAsync(model);
        if (!val.IsValid)
        {
            foreach (var err in val.Errors) ModelState.AddModelError(err.PropertyName, err.ErrorMessage);
            return View(model);
        }

        var settings = await _unitOfWork.Repository<ClinicSettings>().GetByIdAsync(model.Id);
        if (settings is null) return NotFound();

        settings.ClinicName = model.ClinicName.Trim();
        settings.Address = model.Address.Trim();
        settings.Phone = model.Phone.Trim();
        settings.WhatsAppPhoneNumberId = model.WhatsAppPhoneNumberId?.Trim();
        settings.DepositEnabled = model.DepositEnabled;
        settings.DepositPercent = model.DepositPercent;
        settings.CashInstructions = model.CashInstructions?.Trim() ?? string.Empty;
        settings.VodafoneCashInstructions = model.VodafoneCashInstructions?.Trim() ?? string.Empty;
        settings.InstaPayInstructions = model.InstaPayInstructions?.Trim() ?? string.Empty;
        settings.BankTransferInstructions = model.BankTransferInstructions?.Trim() ?? string.Empty;
        settings.CancelWindowHours = model.CancelWindowHours;
        settings.PendingExpiryMinutes = model.PendingExpiryMinutes;
        settings.PublicSlug = model.PublicSlug.Trim().ToLowerInvariant();
        settings.SeoTitle = model.SeoTitle?.Trim();

        var imagesDir = Path.Combine(_env.WebRootPath, "images");
        Directory.CreateDirectory(imagesDir);

        if (model.HeroDoctorImage is { Length: > 0 })
        {
            var heroPath = Path.Combine(imagesDir, "hero-doctor.png");
            await using var stream = new FileStream(heroPath, FileMode.Create);
            await model.HeroDoctorImage.CopyToAsync(stream);
        }

        if (model.ClinicLogoImage is { Length: > 0 })
        {
            var logoPath = Path.Combine(imagesDir, "clinic-logo.png");
            await using var stream = new FileStream(logoPath, FileMode.Create);
            await model.ClinicLogoImage.CopyToAsync(stream);
        }

        await _unitOfWork.SaveChangesAsync();
        await _auditService.LogAsync(_userManager.GetUserId(User), "UpdateClinicSettings", nameof(ClinicSettings), settings.Id.ToString());

        TempData["Success"] = "تم حفظ إعدادات العيادة بنجاح.";
        return RedirectToAction(nameof(Index));
    }
}
