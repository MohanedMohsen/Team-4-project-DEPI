using MediCare.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MediCare.Infrastructure.Services;

public class PendingExpiryHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public PendingExpiryHostedService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var appointmentService = scope.ServiceProvider.GetRequiredService<IAppointmentService>();
                await appointmentService.ExpireStalePendingAsync(stoppingToken);
            }
            catch
            {
            }
        }
    }
}
