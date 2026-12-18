using MediCare.Domain.Enums;

namespace MediCare.Domain.Entities;

public class WhatsAppMessage
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public string WaMessageId { get; set; } = string.Empty;
    public MessageDirection Direction { get; set; } = MessageDirection.Out;
    public MsgType Type { get; set; } = MsgType.Text;
    public string Body { get; set; } = string.Empty;
    public string? MediaUrl { get; set; }
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Sent;
    public int? RelatedAppointmentId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public WhatsAppConversation Conversation { get; set; } = null!;
    public Appointment? RelatedAppointment { get; set; }
}
