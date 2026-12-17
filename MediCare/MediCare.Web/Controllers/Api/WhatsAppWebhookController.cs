using System.Text.Json;
using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers.Api;

[ApiController]
[Route("api/whatsapp/webhook")]
[AllowAnonymous]
public class WhatsAppWebhookController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IBotFlowEngine _botFlowEngine;
    private readonly IUnitOfWork _unitOfWork;

    public WhatsAppWebhookController(
        IConfiguration configuration,
        IBotFlowEngine botFlowEngine,
        IUnitOfWork unitOfWork)
    {
        _configuration = configuration;
        _botFlowEngine = botFlowEngine;
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public IActionResult Verify(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        var expectedToken = _configuration["WhatsApp:VerifyToken"];
        if (mode == "subscribe" && !string.IsNullOrEmpty(expectedToken) && verifyToken == expectedToken)
            return Ok(challenge);

        return StatusCode(StatusCodes.Status403Forbidden);
    }

    [HttpPost]
    public async Task<IActionResult> Receive([FromBody] JsonElement payload, CancellationToken cancellationToken = default)
    {
        if (!payload.TryGetProperty("entry", out var entries))
            return Ok();

        foreach (var entry in entries.EnumerateArray())
        {
            if (!entry.TryGetProperty("changes", out var changes)) continue;
            foreach (var change in changes.EnumerateArray())
            {
                if (!change.TryGetProperty("value", out var value)) continue;

                if (value.TryGetProperty("statuses", out var statuses))
                    await ProcessStatusesAsync(statuses, cancellationToken);

                if (value.TryGetProperty("messages", out var messages))
                    await ProcessMessagesAsync(value, messages, cancellationToken);
            }
        }

        return Ok();
    }

    private async Task ProcessStatusesAsync(JsonElement statuses, CancellationToken cancellationToken)
    {
        foreach (var statusItem in statuses.EnumerateArray())
        {
            var msgId = statusItem.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
            var state = statusItem.TryGetProperty("status", out var stEl) ? stEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(msgId) || string.IsNullOrWhiteSpace(state)) continue;

            var msg = await _unitOfWork.Repository<WhatsAppMessage>()
                .FirstOrDefaultAsync(m => m.WaMessageId == msgId, cancellationToken);

            if (msg is null) continue;

            msg.Status = state switch
            {
                "delivered" => DeliveryStatus.Delivered,
                "read" => DeliveryStatus.Read,
                "failed" => DeliveryStatus.Failed,
                _ => DeliveryStatus.Sent
            };
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task ProcessMessagesAsync(JsonElement value, JsonElement messages, CancellationToken cancellationToken)
    {
        string? senderName = null;
        if (value.TryGetProperty("contacts", out var contacts) && contacts.GetArrayLength() > 0)
        {
            var firstContact = contacts[0];
            if (firstContact.TryGetProperty("profile", out var profile) && profile.TryGetProperty("name", out var nameEl))
                senderName = nameEl.GetString();
        }

        foreach (var msg in messages.EnumerateArray())
        {
            var from = msg.TryGetProperty("from", out var fromEl) ? fromEl.GetString() ?? string.Empty : string.Empty;
            var id = msg.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? string.Empty : string.Empty;
            if (string.IsNullOrWhiteSpace(from)) continue;

            string? textBody = null;
            string? interactiveId = null;
            string? audioMediaId = null;

            if (msg.TryGetProperty("text", out var textObj) && textObj.TryGetProperty("body", out var bodyEl))
                textBody = bodyEl.GetString();

            if (msg.TryGetProperty("interactive", out var interObj))
            {
                if (interObj.TryGetProperty("button_reply", out var btnReply) && btnReply.TryGetProperty("id", out var btnId))
                    interactiveId = btnId.GetString();
                else if (interObj.TryGetProperty("list_reply", out var listReply) && listReply.TryGetProperty("id", out var listId))
                    interactiveId = listId.GetString();
            }

            if (msg.TryGetProperty("audio", out var audioObj) && audioObj.TryGetProperty("id", out var mediaEl))
                audioMediaId = mediaEl.GetString();

            await _botFlowEngine.HandleAsync(new BotIncomingMessageDto
            {
                FromPhone = from,
                WaMessageId = id,
                TextBody = textBody,
                InteractiveId = interactiveId,
                AudioMediaId = audioMediaId,
                SenderProfileName = senderName
            }, cancellationToken);
        }
    }
}
