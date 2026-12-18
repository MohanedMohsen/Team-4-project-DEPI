using System.Text.Json;
using MediCare.Application.Interfaces;
using MediCare.Domain.Entities;
using MediCare.Domain.Interfaces;

namespace MediCare.Application.Services;

public class AuditService : IAuditService
{
    private readonly IUnitOfWork _unitOfWork;

    public AuditService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task LogAsync(
        string? userId,
        string action,
        string entity,
        string entityId,
        object? oldValues = null,
        object? newValues = null,
        CancellationToken cancellationToken = default)
    {
        await _unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
        {
            UserId = userId,
            Action = action,
            Entity = entity,
            EntityId = entityId,
            OldJson = oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewJson = newValues is null ? null : JsonSerializer.Serialize(newValues),
            At = DateTime.UtcNow
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
