using MediCare.Domain.Enums;

namespace MediCare.Domain.Entities;

public class Attachment
{
    public int Id { get; set; }
    public int VisitId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string BlobUrl { get; set; } = string.Empty;
    public AttachmentKind Kind { get; set; } = AttachmentKind.Report;

    public Visit Visit { get; set; } = null!;
}
