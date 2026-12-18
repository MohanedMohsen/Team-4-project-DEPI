using FluentValidation;
using MediCare.Application.Common;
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
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditService _auditService;
    private readonly IValidator<CreateUserVm> _createValidator;
    private readonly IWebHostEnvironment _env;

    private static readonly string[] AllowedImageExtensions = [".png", ".jpg", ".jpeg", ".webp"];

    public UsersController(
        UserManager<ApplicationUser> userManager,
        IUnitOfWork unitOfWork,
        IAuditService auditService,
        IValidator<CreateUserVm> createValidator,
        IWebHostEnvironment env)
    {
        _userManager = userManager;
        _unitOfWork = unitOfWork;
        _auditService = auditService;
        _createValidator = createValidator;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
        var list = new List<(ApplicationUser User, string Role)>();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            list.Add((u, roles.FirstOrDefault() ?? "-"));
        }
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateUserVm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserVm model)
    {
        var val = await _createValidator.ValidateAsync(model);
        if (!val.IsValid)
        {
            foreach (var err in val.Errors) ModelState.AddModelError(err.PropertyName, err.ErrorMessage);
            return View(model);
        }

        var normalizedPhone = PhoneNormalizer.NormalizeEgyptian(model.PhoneNumber);
        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            FullName = model.FullName.Trim(),
            PhoneNumber = normalizedPhone,
            PreferredLanguage = "ar",
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors) ModelState.AddModelError(string.Empty, err.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, model.Role);

        if (model.Role == AppRoles.Doctor)
        {
            var doctor = new Domain.Entities.Doctor
            {
                UserId = user.Id,
                Specialty = string.IsNullOrWhiteSpace(model.Specialty) ? "طب عام" : model.Specialty.Trim(),
                SlotMinutes = model.SlotMinutes > 0 ? model.SlotMinutes : 15,
                AvgConsultMinutes = model.SlotMinutes > 0 ? model.SlotMinutes : 15,
                WhatsAppPhone = normalizedPhone,
                IsPublic = true
            };
            await _unitOfWork.Repository<Domain.Entities.Doctor>().AddAsync(doctor);
            await _unitOfWork.SaveChangesAsync();

            if (model.ProfileImage is { Length: > 0 })
                doctor.ProfileImagePath = await SaveDoctorAssetAsync(model.ProfileImage, "profiles", doctor.Id, null);

            if (model.SignatureImage is { Length: > 0 })
                doctor.SignaturePath = await SaveDoctorAssetAsync(model.SignatureImage, "signatures", doctor.Id, null);

            if (model.PrescriptionTemplateImage is { Length: > 0 })
                doctor.PrescriptionTemplatePath = await SaveDoctorAssetAsync(model.PrescriptionTemplateImage, "templates", doctor.Id, null);
        }
        else if (model.Role == AppRoles.Reception)
        {
            await _unitOfWork.Repository<Receptionist>().AddAsync(new Receptionist
            {
                UserId = user.Id,
                HireDate = DateOnly.FromDateTime(DateTime.Today)
            });
        }

        await _unitOfWork.SaveChangesAsync();
        await _auditService.LogAsync(_userManager.GetUserId(User), "CreateUser", nameof(ApplicationUser), user.Id, null, new { user.Email, model.Role });

        TempData["Success"] = "تم إنشاء المستخدم بنجاح.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        var roles = await _userManager.GetRolesAsync(user);
        var doctor = await _unitOfWork.Repository<Domain.Entities.Doctor>().FirstOrDefaultAsync(d => d.UserId == user.Id);

        return View(new EditUserVm
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            Role = roles.FirstOrDefault() ?? AppRoles.Reception,
            IsActive = user.IsActive,
            Specialty = doctor?.Specialty,
            ProfileImagePath = doctor?.ProfileImagePath,
            SignaturePath = doctor?.SignaturePath,
            PrescriptionTemplatePath = doctor?.PrescriptionTemplatePath,
            TemplateTopMm = doctor?.TemplateTopMm ?? 40,
            TemplateBottomMm = doctor?.TemplateBottomMm ?? 35,
            TemplateSideMm = doctor?.TemplateSideMm ?? 15,
            TemplateHasSignature = doctor?.TemplateHasSignature ?? false
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditUserVm model)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user is null) return NotFound();

        user.FullName = model.FullName.Trim();
        user.PhoneNumber = PhoneNormalizer.NormalizeEgyptian(model.PhoneNumber);
        user.IsActive = model.IsActive;
        await _userManager.UpdateAsync(user);

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (!currentRoles.Contains(model.Role))
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, model.Role);
        }

        if (model.Role == AppRoles.Doctor)
        {
            var doctor = await _unitOfWork.Repository<Domain.Entities.Doctor>().FirstOrDefaultAsync(d => d.UserId == user.Id);
            if (doctor is not null)
            {
                if (!string.IsNullOrWhiteSpace(model.Specialty))
                    doctor.Specialty = model.Specialty.Trim();

                if (model.RemoveProfileImage)
                {
                    DeleteDoctorAsset(doctor.ProfileImagePath);
                    doctor.ProfileImagePath = null;
                }
                else if (model.ProfileImage is { Length: > 0 })
                {
                    doctor.ProfileImagePath = await SaveDoctorAssetAsync(model.ProfileImage, "profiles", doctor.Id, doctor.ProfileImagePath);
                }

                if (model.RemoveSignature)
                {
                    DeleteDoctorAsset(doctor.SignaturePath);
                    doctor.SignaturePath = null;
                }
                else if (model.SignatureImage is { Length: > 0 })
                {
                    doctor.SignaturePath = await SaveDoctorAssetAsync(model.SignatureImage, "signatures", doctor.Id, doctor.SignaturePath);
                }

                if (model.RemovePrescriptionTemplate)
                {
                    DeleteDoctorAsset(doctor.PrescriptionTemplatePath);
                    doctor.PrescriptionTemplatePath = null;
                }
                else if (model.PrescriptionTemplateImage is { Length: > 0 })
                {
                    doctor.PrescriptionTemplatePath = await SaveDoctorAssetAsync(model.PrescriptionTemplateImage, "templates", doctor.Id, doctor.PrescriptionTemplatePath);
                }

                doctor.TemplateTopMm = Math.Clamp(model.TemplateTopMm, 0, 120);
                doctor.TemplateBottomMm = Math.Clamp(model.TemplateBottomMm, 0, 120);
                doctor.TemplateSideMm = Math.Clamp(model.TemplateSideMm, 0, 60);
                doctor.TemplateHasSignature = model.TemplateHasSignature;

                await _unitOfWork.SaveChangesAsync();
            }
        }

        await _auditService.LogAsync(_userManager.GetUserId(User), "EditUser", nameof(ApplicationUser), user.Id, null, new { model.FullName, model.Role, model.IsActive });
        TempData["Success"] = "تم تحديث بيانات المستخدم.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string?> SaveDoctorAssetAsync(IFormFile file, string folder, int doctorId, string? existingRelativePath)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(ext))
            return existingRelativePath;

        DeleteDoctorAsset(existingRelativePath);

        var dir = Path.Combine(_env.WebRootPath, "uploads", "doctors", folder);
        Directory.CreateDirectory(dir);
        var fileName = $"{doctorId}_{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(dir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/doctors/{folder}/{fileName}";
    }

    private void DeleteDoctorAsset(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || string.IsNullOrWhiteSpace(_env.WebRootPath))
            return;

        var trimmed = relativePath.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_env.WebRootPath, trimmed));
        var allowedRoot = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads", "doctors"));

        if (fullPath.StartsWith(allowedRoot, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        user.IsActive = !user.IsActive;
        await _userManager.UpdateAsync(user);
        TempData["Success"] = user.IsActive ? "تم تفعيل الحساب." : "تم تعطيل الحساب.";
        return RedirectToAction(nameof(Index));
    }
}
