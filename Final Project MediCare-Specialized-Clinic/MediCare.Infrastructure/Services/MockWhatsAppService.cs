using MediCare.Application.Common;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using MediCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MediCare.Infrastructure.Services;

public class MockWhatsAppService : IWhatsAppService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<MockWhatsAppService> _logger;

    public MockWhatsAppService(ApplicationDbContext context, ILogger<MockWhatsAppService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public Task<string?> SendTextAsync(string phone, string text, int? relatedAppointmentId = null, CancellationToken cancellationToken = default)
        => LogSessionReplyAsync(phone, MsgType.Text, text, null, relatedAppointmentId, cancellationToken);

    public Task<string?> SendInteractiveMenuAsync(string phone, string bodyText, IReadOnlyList<(string Id, string Title)> buttons, int? relatedAppointmentId = null, CancellationToken cancellationToken = default)
    {
        var summary = bodyText + " [" + string.Join(" | ", buttons.Select(b => b.Title)) + "]";
        return LogSessionReplyAsync(phone, MsgType.Interactive, summary, null, relatedAppointmentId, cancellationToken);
    }

    public Task<string?> SendDocumentAsync(string phone, string fileName, byte[] pdfBytes, string? caption = null, int? relatedAppointmentId = null, CancellationToken cancellationToken = default)
    {
        var body = string.IsNullOrWhiteSpace(caption) ? $"[Document: {fileName} ({pdfBytes.Length} bytes)]" : $"{caption} [Document: {fileName}]";
        return LogSessionReplyAsync(phone, MsgType.Document, body, fileName, relatedAppointmentId, cancellationToken);
    }

    public Task<byte[]?> DownloadMediaAsync(string mediaId, CancellationToken cancellationToken = default)
        => Task.FromResult<byte[]?>(null);

    private async Task<string?> LogSessionReplyAsync(
        string phone,
        MsgType type,
        string body,
        string? mediaUrl,
        int? relatedAppointmentId,
        CancellationToken cancellationToken)
    {
        var normalized = PhoneNormalizer.NormalizeEgyptian(phone);
        if (string.IsNullOrWhiteSpace(normalized) || normalized == "+")
            return null;

        var conversation = await _context.WhatsAppConversations
            .FirstOrDefaultAsync(c => c.Phone == normalized, cancellationToken);

        if (conversation is null || !conversation.IsWindowOpen())
        {
            _logger.LogInformation("Blocked outbound WhatsApp to {Phone}: no active 24h inbound session.", normalized);
            return null;
        }

        var waMessageId = $"mock-{Guid.NewGuid():N}";
        _context.WhatsAppMessages.Add(new WhatsAppMessage
        {
            ConversationId = conversation.Id,
            WaMessageId = waMessageId,
            Direction = MessageDirection.Out,
            Type = type,
            Body = body,
            MediaUrl = mediaUrl,
            Status = DeliveryStatus.Sent,
            RelatedAppointmentId = relatedAppointmentId,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("MockWhatsApp session reply {MessageId} to {Phone}: {Body}", waMessageId, normalized, body);
        return waMessageId;
    }
}
