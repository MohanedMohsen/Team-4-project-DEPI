using MediCare.Domain.Enums;

namespace MediCare.Domain.Entities;

public class WhatsAppConversation
{
    public int Id { get; set; }
    public string Phone { get; set; } = string.Empty;
    public ConversationState State { get; set; } = ConversationState.Idle;
    public string ContextJson { get; set; } = "{}";
    public DateTime LastInboundAt { get; set; } = DateTime.UtcNow;
    public DateTime WindowExpiresAt { get; set; } = DateTime.UtcNow;

    public ICollection<WhatsAppMessage> Messages { get; set; } = new List<WhatsAppMessage>();

    public bool IsWindowOpen() => DateTime.UtcNow < WindowExpiresAt;
}
