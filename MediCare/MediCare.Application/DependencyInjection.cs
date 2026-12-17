using FluentValidation;
using MediCare.Application.Interfaces;
using MediCare.Application.Services;
using MediCare.Application.StateMachine;
using MediCare.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IAppointmentStateMachine, AppointmentStateMachine>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddScoped<IVisitService, VisitService>();
        services.AddScoped<IBotFlowEngine, BotFlowEngine>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IStaffChatService, StaffChatService>();

        return services;
    }
}
