namespace MediCare.Domain.Interfaces;

public interface IWhatsAppService
{
    Task<string?> SendTextAsync(string phone, string text, int? relatedAppointmentId = null, CancellationToken cancellationToken = default);
    Task<string?> SendInteractiveMenuAsync(string phone, string bodyText, IReadOnlyList<(string Id, string Title)> buttons, int? relatedAppointmentId = null, CancellationToken cancellationToken = default);
    Task<string?> SendDocumentAsync(string phone, string fileName, byte[] pdfBytes, string? caption = null, int? relatedAppointmentId = null, CancellationToken cancellationToken = default);
    Task<byte[]?> DownloadMediaAsync(string mediaId, CancellationToken cancellationToken = default);
}
