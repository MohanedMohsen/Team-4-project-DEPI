using MediCare.Domain.Constants;
using MediCare.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.Infrastructure.Persistence.Seeders;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        var oldReceptionist = await roleManager.FindByNameAsync("Receptionist");
        if (oldReceptionist is not null)
        {
            oldReceptionist.Name = AppRoles.Reception;
            oldReceptionist.NormalizedName = AppRoles.Reception.ToUpperInvariant();
            await roleManager.UpdateAsync(oldReceptionist);
        }

        var oldPatientRole = await roleManager.FindByNameAsync("Patient");
        if (oldPatientRole is not null)
        {
            var usersInPatient = await userManager.GetUsersInRoleAsync("Patient");
            foreach (var u in usersInPatient)
                await userManager.RemoveFromRoleAsync(u, "Patient");
            await roleManager.DeleteAsync(oldPatientRole);
        }

        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole(roleName));
            }
        }

        const string adminEmail = "admin@medicare.local";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "مدير النظام",
                PhoneNumber = "+201000000001",
                PreferredLanguage = "ar",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(adminUser, "Admin@123456");
            if (createResult.Succeeded)
                await userManager.AddToRoleAsync(adminUser, AppRoles.Admin);
        }

        if (!await context.Doctors.AnyAsync())
        {
            const string docEmail = "doctor@medicare.local";
            var docUser = await userManager.FindByEmailAsync(docEmail);
            if (docUser is null)
            {
                docUser = new ApplicationUser
                {
                    UserName = docEmail,
                    Email = docEmail,
                    EmailConfirmed = true,
                    FullName = "أحمد منصور",
                    PhoneNumber = "+201000000002",
                    PreferredLanguage = "ar",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                var res = await userManager.CreateAsync(docUser, "Doctor@123456");
                if (res.Succeeded) await userManager.AddToRoleAsync(docUser, AppRoles.Doctor);
            }

            var doctor = new Doctor
            {
                UserId = docUser.Id,
                Specialty = "استشاري الباطنة العامة",
                Bio = "خبرة أكثر من 12 عاماً في تشخيص وعلاج أمراض الباطنة والمتابعة الدقيقة.",
                AvgConsultMinutes = 15,
                SlotMinutes = 15,
                WhatsAppPhone = "+201000000002",
                IsPublic = true
            };
            context.Doctors.Add(doctor);
            await context.SaveChangesAsync();

            for (int day = 0; day <= 4; day++)
            {
                context.WorkingHours.Add(new WorkingHour
                {
                    DoctorId = doctor.Id,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(10, 0),
                    EndTime = new TimeOnly(18, 0)
                });
            }
            context.WorkingHours.Add(new WorkingHour
            {
                DoctorId = doctor.Id,
                DayOfWeek = 6,
                StartTime = new TimeOnly(11, 0),
                EndTime = new TimeOnly(16, 0)
            });
            await context.SaveChangesAsync();
        }

        if (!await context.Receptionists.AnyAsync())
        {
            const string recEmail = "reception@medicare.local";
            var recUser = await userManager.FindByEmailAsync(recEmail);
            if (recUser is null)
            {
                recUser = new ApplicationUser
                {
                    UserName = recEmail,
                    Email = recEmail,
                    EmailConfirmed = true,
                    FullName = "مكتب الاستقبال",
                    PhoneNumber = "+201000000003",
                    PreferredLanguage = "ar",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                var res = await userManager.CreateAsync(recUser, "Reception@123");
                if (res.Succeeded) await userManager.AddToRoleAsync(recUser, AppRoles.Reception);
            }

            context.Receptionists.Add(new Receptionist
            {
                UserId = recUser.Id,
                HireDate = DateOnly.FromDateTime(DateTime.Today)
            });
            await context.SaveChangesAsync();
        }

        if (!await context.ClinicSettings.AnyAsync())
        {
            context.ClinicSettings.Add(new ClinicSettings
            {
                ClinicName = "عيادة ميديكير التخصصية",
                Address = "القاهرة - مدينة نصر - شارع عباس العقاد",
                Phone = "+201000000000",
                DepositEnabled = false,
                DepositPercent = 25m,
                CancelWindowHours = 12,
                PublicSlug = "medicare-clinic",
                SeoTitle = "عيادة ميديكير التخصصية | حجز كشف أونلاين"
            });
            await context.SaveChangesAsync();
        }

        if (!await context.Services.AnyAsync())
        {
            context.Services.AddRange(
                new Service { Name = "كشف جديد", Duration = 20, Price = 350m, IsActive = true },
                new Service { Name = "إعادة كشف / استشارة", Duration = 15, Price = 150m, IsActive = true },
                new Service { Name = "فحص سريع", Duration = 10, Price = 200m, IsActive = true }
            );
            await context.SaveChangesAsync();
        }
    }
}
