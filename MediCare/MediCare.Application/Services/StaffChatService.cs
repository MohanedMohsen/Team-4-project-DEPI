using MediCare.Application.Common;
using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Domain.Entities;
using MediCare.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Application.Services;

public class StaffChatService : IStaffChatService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRealtimeNotifier _realtimeNotifier;

    public StaffChatService(IUnitOfWork unitOfWork, IRealtimeNotifier realtimeNotifier)
    {
        _unitOfWork = unitOfWork;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<StaffChatSnapshotDto> GetSnapshotAsync(string userId, int take = 80, CancellationToken cancellationToken = default)
    {
        var messages = await _unitOfWork.Repository<ChatMessage>().Query()
            .AsNoTracking()
            .Include(m => m.SenderUser).ThenInclude(u => u.Doctor)
            .Include(m => m.SenderUser).ThenInclude(u => u.Receptionist)
            .OrderByDescending(m => m.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

        messages.Reverse();

        var readState = await _unitOfWork.Repository<ChatReadState>().Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.UserId == userId, cancellationToken);

        var lastReadId = readState?.LastReadMessageId ?? 0;

        var unreadCount = await _unitOfWork.Repository<ChatMessage>().Query()
            .AsNoTracking()
            .CountAsync(m => m.Id > lastReadId && m.SenderUserId != userId, cancellationToken);

        var latestId = messages.Count > 0 ? messages[^1].Id : lastReadId;

        return new StaffChatSnapshotDto
        {
            CurrentUserId = userId,
            UnreadCount = unreadCount,
            LatestMessageId = latestId,
            Messages = messages.Select(MapDto).ToList()
        };
    }

    public async Task<IReadOnlyList<StaffChatMessageDto>> GetRecentMessagesAsync(int take = 20, CancellationToken cancellationToken = default)
    {
        var messages = await _unitOfWork.Repository<ChatMessage>().Query()
            .AsNoTracking()
            .Include(m => m.SenderUser).ThenInclude(u => u.Doctor)
            .Include(m => m.SenderUser).ThenInclude(u => u.Receptionist)
            .OrderByDescending(m => m.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

        return messages.Select(MapDto).ToList();
    }

    public async Task<StaffChatMessageDto> SendMessageAsync(string senderUserId, string rawBody, CancellationToken cancellationToken = default)
    {
        var body = (rawBody ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(body))
            throw new ArgumentException("لا يمكن إرسال رسالة فارغة.");

        if (body.Length > 1000)
            throw new ArgumentException("الرسالة يجب ألا تتجاوز 1000 حرف.");

        var sender = await _unitOfWork.Repository<ApplicationUser>().Query()
            .AsNoTracking()
            .Include(u => u.Doctor)
            .Include(u => u.Receptionist)
            .FirstOrDefaultAsync(u => u.Id == senderUserId && u.IsActive, cancellationToken)
            ?? throw new UnauthorizedAccessException("حساب الموظف غير نشط أو غير مصرح.");

        var entity = new ChatMessage
        {
            SenderUserId = sender.Id,
            Body = body,
            SentAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<ChatMessage>().AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await UpsertReadStateAsync(sender.Id, entity.Id, cancellationToken);

        entity.SenderUser = sender;
        var dto = MapDto(entity);

        await _realtimeNotifier.NotifyStaffMessageAsync(dto, cancellationToken);
        return dto;
    }

    public async Task MarkAsReadAsync(string userId, int? upToMessageId = null, CancellationToken cancellationToken = default)
    {
        var targetId = upToMessageId ?? await _unitOfWork.Repository<ChatMessage>().Query()
            .AsNoTracking()
            .Select(m => (int?)m.Id)
            .MaxAsync(cancellationToken) ?? 0;

        await UpsertReadStateAsync(userId, targetId, cancellationToken);
    }

    private async Task UpsertReadStateAsync(string userId, int targetMessageId, CancellationToken cancellationToken)
    {
        var state = await _unitOfWork.Repository<ChatReadState>().Query()
            .FirstOrDefaultAsync(r => r.UserId == userId, cancellationToken);

        if (state is null)
        {
            await _unitOfWork.Repository<ChatReadState>().AddAsync(new ChatReadState
            {
                UserId = userId,
                LastReadMessageId = targetMessageId,
                LastReadAt = DateTime.UtcNow
            }, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        if (targetMessageId > state.LastReadMessageId)
            state.LastReadMessageId = targetMessageId;

        state.LastReadAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static StaffChatMessageDto MapDto(ChatMessage m)
    {
        var roleLabel = m.SenderUser.Doctor is not null
            ? "طبيب"
            : m.SenderUser.Receptionist is not null
                ? "الاستقبال"
                : "مدير النظام";

        var localTime = m.SentAt.Kind == DateTimeKind.Utc
            ? m.SentAt.ToLocalTime()
            : DateTime.SpecifyKind(m.SentAt, DateTimeKind.Utc).ToLocalTime();

        return new StaffChatMessageDto
        {
            Id = m.Id,
            SenderUserId = m.SenderUserId,
            SenderName = m.SenderUser.FullName,
            SenderRoleLabel = roleLabel,
            Body = m.Body,
            SentAtUtc = m.SentAt,
            SentAtFormatted = ArabicTimeFormatter.FormatDateTime(localTime)
        };
    }
}
