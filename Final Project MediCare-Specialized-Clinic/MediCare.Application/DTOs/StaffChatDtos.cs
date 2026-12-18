namespace MediCare.Application.DTOs;

public class StaffChatMessageDto
{
    public int Id { get; set; }
    public string SenderUserId { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string SenderRoleLabel { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; }
    public string SentAtFormatted { get; set; } = string.Empty;
}

public class StaffChatSnapshotDto
{
    public string CurrentUserId { get; set; } = string.Empty;
    public int UnreadCount { get; set; }
    public int LatestMessageId { get; set; }
    public IReadOnlyList<StaffChatMessageDto> Messages { get; set; } = [];
}

public class SendChatMessageDto
{
    public string Body { get; set; } = string.Empty;
}

public class MarkChatReadDto
{
    public int? LastReadMessageId { get; set; }
}
