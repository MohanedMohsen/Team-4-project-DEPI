using FluentValidation;
using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Domain.Constants;
using MediCare.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Doctor},{AppRoles.Reception}")]
[Route("StaffChat")]
public class StaffChatController : Controller
{
    private readonly IStaffChatService _staffChatService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IValidator<SendChatMessageDto> _validator;

    public StaffChatController(
        IStaffChatService staffChatService,
        UserManager<ApplicationUser> userManager,
        IValidator<SendChatMessageDto> validator)
    {
        _staffChatService = staffChatService;
        _userManager = userManager;
        _validator = validator;
    }

    [HttpGet("State")]
    public async Task<IActionResult> State(CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var snapshot = await _staffChatService.GetSnapshotAsync(userId, 80, cancellationToken);
        return Json(snapshot);
    }

    [HttpPost("Send")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send([FromBody] SendChatMessageDto dto, CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var val = await _validator.ValidateAsync(dto ?? new SendChatMessageDto(), cancellationToken);
        if (!val.IsValid)
            return BadRequest(new { error = val.Errors[0].ErrorMessage });

        var created = await _staffChatService.SendMessageAsync(userId, dto!.Body, cancellationToken);
        return Json(created);
    }

    [HttpPost("MarkRead")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead([FromBody] MarkChatReadDto? dto, CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        await _staffChatService.MarkAsReadAsync(userId, dto?.LastReadMessageId, cancellationToken);
        return Json(new { unreadCount = 0 });
    }
}
