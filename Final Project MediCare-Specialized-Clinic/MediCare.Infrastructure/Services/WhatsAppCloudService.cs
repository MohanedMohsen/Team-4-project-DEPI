using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediCare.Application.Common;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using MediCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MediCare.Infrastructure.Services;

public class WhatsAppCloudService : IWhatsAppService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<WhatsAppCloudService> _logger;

    public WhatsAppCloudService(
        HttpClient httpClient,
        IConfiguration configuration,
        ApplicationDbContext context,
        ILogger<WhatsAppCloudService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _context = context;
        _logger = logger;
    }

    public async Task<string?> SendTextAsync(string phone, string text, int? relatedAppointmentId = null, CancellationToken cancellationToken = default)
    {
        var conversation = await GetOpenSessionAsync(phone, cancellationToken);
        if (conversation is null) return null;

        var payload = new
        {
            messaging_product = "whatsapp",
            to = FormatMetaPhone(phone),
            type = "text",
            text = new { body = text }
        };

        var msgId = await PostMessageAsync(payload, cancellationToken);
        await PersistMessageAsync(conversation.Id, MsgType.Text, text, null, msgId, relatedAppointmentId, cancellationToken);
        return msgId;
    }

    public async Task<string?> SendInteractiveMenuAsync(string phone, string bodyText, IReadOnlyList<(string Id, string Title)> buttons, int? relatedAppointmentId = null, CancellationToken cancellationToken = default)
    {
        var conversation = await GetOpenSessionAsync(phone, cancellationToken);
        if (conversation is null) return null;

        var payload = new
        {
            messaging_product = "whatsapp",
            to = FormatMetaPhone(phone),
            type = "interactive",
            interactive = new
            {
                type = "list",
                body = new { text = bodyText },
                action = new
                {
                    button = "اختر من القائمة",
                    sections = new[]
                    {
                        new
                        {
                            title = "الخدمات",
                            rows = buttons.Select(b => new { id = b.Id, title = b.Title }).ToArray()
                        }
                    }
                }
            }
        };

        var msgId = await PostMessageAsync(payload, cancellationToken);
        await PersistMessageAsync(conversation.Id, MsgType.Interactive, bodyText, null, msgId, relatedAppointmentId, cancellationToken);
        return msgId;
    }

    public async Task<string?> SendDocumentAsync(string phone, string fileName, byte[] pdfBytes, string? caption = null, int? relatedAppointmentId = null, CancellationToken cancellationToken = default)
    {
        var conversation = await GetOpenSessionAsync(phone, cancellationToken);
        if (conversation is null) return null;

        var phoneNumberId = _configuration["WhatsApp:PhoneNumberId"];
        var accessToken = _configuration["WhatsApp:AccessToken"];
        if (string.IsNullOrWhiteSpace(phoneNumberId) || string.IsNullOrWhiteSpace(accessToken))
            return null;

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("whatsapp"), "messaging_product");
        var fileContent = new ByteArrayContent(pdfBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(fileContent, "file", fileName);

        using var uploadReq = new HttpRequestMessage(HttpMethod.Post, $"https://graph.facebook.com/v20.0/{phoneNumberId}/media");
        uploadReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        uploadReq.Content = form;

        var uploadRes = await _httpClient.SendAsync(uploadReq, cancellationToken);
        if (!uploadRes.IsSuccessStatusCode)
        {
            var uploadError = await uploadRes.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("WhatsApp Cloud API media upload error {StatusCode}: {Error}", uploadRes.StatusCode, uploadError);
            return null;
        }

        using var doc = await JsonDocument.ParseAsync(await uploadRes.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var mediaId = doc.RootElement.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
        if (string.IsNullOrWhiteSpace(mediaId))
        {
            _logger.LogError("WhatsApp Cloud API media upload returned no media id.");
            return null;
        }

        var payload = new
        {
            messaging_product = "whatsapp",
            to = FormatMetaPhone(phone),
            type = "document",
            document = new { id = mediaId, filename = fileName, caption = caption ?? fileName }
        };

        var msgId = await PostMessageAsync(payload, cancellationToken);
        await PersistMessageAsync(conversation.Id, MsgType.Document, caption ?? fileName, fileName, msgId, relatedAppointmentId, cancellationToken);
        return msgId;
    }

    public async Task<byte[]?> DownloadMediaAsync(string mediaId, CancellationToken cancellationToken = default)
    {
        var accessToken = _configuration["WhatsApp:AccessToken"];
        if (string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(mediaId))
            return null;

        using var metaReq = new HttpRequestMessage(HttpMethod.Get, $"https://graph.facebook.com/v20.0/{mediaId}");
        metaReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var metaRes = await _httpClient.SendAsync(metaReq, cancellationToken);
        if (!metaRes.IsSuccessStatusCode) return null;

        using var doc = await JsonDocument.ParseAsync(await metaRes.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var url = doc.RootElement.TryGetProperty("url", out var urlProp) ? urlProp.GetString() : null;
        if (string.IsNullOrWhiteSpace(url)) return null;

        using var dlReq = new HttpRequestMessage(HttpMethod.Get, url);
        dlReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var dlRes = await _httpClient.SendAsync(dlReq, cancellationToken);
        return dlRes.IsSuccessStatusCode ? await dlRes.Content.ReadAsByteArrayAsync(cancellationToken) : null;
    }

    private async Task<WhatsAppConversation?> GetOpenSessionAsync(string phone, CancellationToken cancellationToken)
    {
        var normalized = PhoneNormalizer.NormalizeEgyptian(phone);
        var conversation = await _context.WhatsAppConversations
            .FirstOrDefaultAsync(c => c.Phone == normalized, cancellationToken);

        if (conversation is null || !conversation.IsWindowOpen())
        {
            _logger.LogWarning("Skipped WhatsApp Cloud reply to {Phone}: 24h free session window is not open.", normalized);
            return null;
        }

        return conversation;
    }

    private async Task<string?> PostMessageAsync(object payload, CancellationToken cancellationToken)
    {
        var phoneNumberId = _configuration["WhatsApp:PhoneNumberId"];
        var accessToken = _configuration["WhatsApp:AccessToken"];
        if (string.IsNullOrWhiteSpace(phoneNumberId) || string.IsNullOrWhiteSpace(accessToken))
        {
            _logger.LogWarning("WhatsApp Cloud API is enabled but credentials are missing.");
            return null;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://graph.facebook.com/v20.0/{phoneNumberId}/messages");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = JsonContent.Create(payload);

        var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("WhatsApp Cloud API error {StatusCode}: {Error}", response.StatusCode, err);
            return null;
        }

        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        if (doc.RootElement.TryGetProperty("messages", out var msgs) && msgs.GetArrayLength() > 0)
            return msgs[0].GetProperty("id").GetString();

        return Guid.NewGuid().ToString("N");
    }

    private async Task PersistMessageAsync(int conversationId, MsgType type, string body, string? mediaUrl, string? msgId, int? relatedAppointmentId, CancellationToken cancellationToken)
    {
        _context.WhatsAppMessages.Add(new WhatsAppMessage
        {
            ConversationId = conversationId,
            WaMessageId = string.IsNullOrWhiteSpace(msgId) ? $"failed-{Guid.NewGuid():N}" : msgId,
            Direction = MessageDirection.Out,
            Type = type,
            Body = body,
            MediaUrl = mediaUrl,
            Status = string.IsNullOrWhiteSpace(msgId) ? DeliveryStatus.Failed : DeliveryStatus.Sent,
            RelatedAppointmentId = relatedAppointmentId,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static string FormatMetaPhone(string phone)
        => PhoneNormalizer.NormalizeEgyptian(phone).TrimStart('+');
}
