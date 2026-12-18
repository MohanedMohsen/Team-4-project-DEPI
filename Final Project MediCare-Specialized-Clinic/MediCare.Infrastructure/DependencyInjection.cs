using MediCare.Application.Interfaces;
using MediCare.Domain.Entities;
using MediCare.Domain.Interfaces;
using MediCare.Infrastructure.Persistence;
using MediCare.Infrastructure.Persistence.Repositories;
using MediCare.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MediCare.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructureData(configuration);

        services.AddScoped<IPrescriptionPdfService, QuestPdfService>();
        services.TryAddScoped<IRealtimeNotifier, NullRealtimeNotifier>();
        services.AddHostedService<PendingExpiryHostedService>();

        services.AddHttpClient<SendGridEmailService>();
        services.AddScoped<IEmailSender>(sp => sp.GetRequiredService<SendGridEmailService>());

        var whatsAppEnabled = configuration.GetValue<bool>("WhatsApp:Enabled");
        if (whatsAppEnabled)
        {
            services.AddHttpClient<WhatsAppCloudService>();
            services.AddScoped<IWhatsAppService>(sp => sp.GetRequiredService<WhatsAppCloudService>());
        }
        else
        {
            services.AddScoped<IWhatsAppService, MockWhatsAppService>();
        }

        return services;
    }

    public static IServiceCollection AddInfrastructureData(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredLength = 8;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.User.RequireUniqueEmail = true;
        })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}