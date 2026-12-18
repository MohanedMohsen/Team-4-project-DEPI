using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Web.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Services;

public class SignalRRealtimeNotifier : IRealtimeNotifier
{
    private readonly IHubContext<ReceptionHub> _hubContext;

    public SignalRRealtimeNotifier(IHubContext<ReceptionHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task NotifyQueueUpdatedAsync(int doctorId, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.Group("Reception").SendAsync("QueueUpdated", doctorId, cancellationToken);
        await _hubContext.Clients.Group($"Doctor_{doctorId}").SendAsync("QueueUpdated", doctorId, cancellationToken);
    }

    public async Task NotifyStaffMessageAsync(StaffChatMessageDto message, CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients.Group("StaffChat").SendAsync("StaffMessageReceived", message, cancellationToken);
    }
}
