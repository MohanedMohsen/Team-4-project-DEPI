namespace MediCare.Domain.Entities;

public class ChatMessage
{
    public int Id { get; set; }
    public string SenderUserId { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser SenderUser { get; set; } = null!;
}

public class ChatReadState
{
    public string UserId { get; set; } = string.Empty;
    public int LastReadMessageId { get; set; }
    public DateTime LastReadAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}
