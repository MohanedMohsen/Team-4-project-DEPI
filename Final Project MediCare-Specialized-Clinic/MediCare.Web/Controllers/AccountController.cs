using FluentValidation;
using MediCare.Application.Common;
using MediCare.Domain.Constants;
using MediCare.Domain.Entities;
using MediCare.Domain.Interfaces;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailSender _emailSender;
    private readonly IValidator<LoginViewModel> _loginValidator;
    private readonly IValidator<ForgotPasswordViewModel> _forgotValidator;
    private readonly IValidator<ResetPasswordViewModel> _resetValidator;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IEmailSender emailSender,
        IValidator<LoginViewModel> loginValidator,
        IValidator<ForgotPasswordViewModel> forgotValidator,
        IValidator<ResetPasswordViewModel> resetValidator)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailSender = emailSender;
        _loginValidator = loginValidator;
        _forgotValidator = forgotValidator;
        _resetValidator = resetValidator;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectByRole(User);

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        var val = await _loginValidator.ValidateAsync(model);
        if (!val.IsValid)
        {
            foreach (var err in val.Errors) ModelState.AddModelError(err.PropertyName, err.ErrorMessage);
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "بيانات الدخول غير صحيحة أو الحساب معطل.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.IsLockedOut)
            return RedirectToAction(nameof(Lockout));

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "البريد الإلكتروني أو كلمة المرور غير صحيحة.");
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        var roles = await _userManager.GetRolesAsync(user);
        return RedirectByRoles(roles);
    }

    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        var val = await _forgotValidator.ValidateAsync(model);
        if (!val.IsValid)
        {
            foreach (var err in val.Errors) ModelState.AddModelError(err.PropertyName, err.ErrorMessage);
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user is not null)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var callbackUrl = Url.Action(nameof(ResetPassword), "Account", new { email = user.Email, token }, Request.Scheme);
            await _emailSender.SendAsync(
                user.Email!,
                "إعادة تعيين كلمة المرور - MediCare",
                $"<p>لإعادة تعيين كلمة المرور اضغط هنا: <a href='{callbackUrl}'>إعادة تعيين</a></p>");
        }

        TempData["Success"] = "إذا كان البريد مسجلاً لدينا فستصلك رسالة لإعادة تعيين كلمة المرور.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ResetPassword(string email, string token)
        => View(new ResetPasswordViewModel { Email = email, Token = token });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        var val = await _resetValidator.ValidateAsync(model);
        if (!val.IsValid)
        {
            foreach (var err in val.Errors) ModelState.AddModelError(err.PropertyName, err.ErrorMessage);
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null)
        {
            TempData["Success"] = "تم تحديث كلمة المرور.";
            return RedirectToAction(nameof(Login));
        }

        var result = await _userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors) ModelState.AddModelError(string.Empty, err.Description);
            return View(model);
        }

        TempData["Success"] = "تم تغيير كلمة المرور بنجاح. يمكنك تسجيل الدخول الآن.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult Lockout() => View();

    [HttpGet]
    public IActionResult AccessDenied() => View();

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));

        return View(new ProfileViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            PreferredLanguage = user.PreferredLanguage
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));

        user.FullName = model.FullName.Trim();
        user.PreferredLanguage = model.PreferredLanguage;
        if (!string.IsNullOrWhiteSpace(model.PhoneNumber))
            user.PhoneNumber = PhoneNormalizer.NormalizeEgyptian(model.PhoneNumber);

        await _userManager.UpdateAsync(user);

        if (!string.IsNullOrWhiteSpace(model.CurrentPassword) && !string.IsNullOrWhiteSpace(model.NewPassword))
        {
            var pwRes = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!pwRes.Succeeded)
            {
                foreach (var err in pwRes.Errors) ModelState.AddModelError(string.Empty, err.Description);
                return View(model);
            }
        }

        TempData["Success"] = "تم تحديث الملف الشخصي بنجاح.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    private IActionResult RedirectByRole(System.Security.Claims.ClaimsPrincipal principal)
    {
        if (principal.IsInRole(AppRoles.Admin)) return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        if (principal.IsInRole(AppRoles.Doctor)) return RedirectToAction("Index", "Dashboard", new { area = "Doctor" });
        if (principal.IsInRole(AppRoles.Reception)) return RedirectToAction("Index", "Dashboard", new { area = "Reception" });
        return RedirectToAction("Index", "Home");
    }

    private IActionResult RedirectByRoles(IList<string> roles)
    {
        if (roles.Contains(AppRoles.Admin)) return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        if (roles.Contains(AppRoles.Doctor)) return RedirectToAction("Index", "Dashboard", new { area = "Doctor" });
        if (roles.Contains(AppRoles.Reception)) return RedirectToAction("Index", "Dashboard", new { area = "Reception" });
        return RedirectToAction("Index", "Home");
    }
}
