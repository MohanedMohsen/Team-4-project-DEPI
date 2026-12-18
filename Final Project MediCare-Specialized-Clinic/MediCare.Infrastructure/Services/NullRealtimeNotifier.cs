using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;

namespace MediCare.Infrastructure.Services;

public class NullRealtimeNotifier : IRealtimeNotifier
{
    public Task NotifyQueueUpdatedAsync(int doctorId, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task NotifyStaffMessageAsync(StaffChatMessageDto message, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
