using MediCare.Domain.Entities;
using MediCare.Domain.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.ViewComponents;

public class ClinicBrandViewComponent : ViewComponent
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IWebHostEnvironment _env;

    public ClinicBrandViewComponent(IUnitOfWork unitOfWork, IWebHostEnvironment env)
    {
        _unitOfWork = unitOfWork;
        _env = env;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var settings = await _unitOfWork.Repository<ClinicSettings>().Query()
            .AsNoTracking()
            .FirstOrDefaultAsync();

        var customLogoPath = Path.Combine(_env.WebRootPath, "images", "clinic-logo.png");
        var logoUrl = File.Exists(customLogoPath) ? "/images/clinic-logo.png" : "/images/clinic-logo.svg";

        return View(new ClinicBrandVm
        {
            ClinicName = settings?.ClinicName ?? "عيادة ميديكير",
            PublicSlug = settings?.PublicSlug ?? "medicare-clinic",
            LogoUrl = logoUrl
        });
    }
}

public class ClinicBrandVm
{
    public string ClinicName { get; set; } = "عيادة ميديكير";
    public string PublicSlug { get; set; } = "medicare-clinic";
    public string LogoUrl { get; set; } = "/images/clinic-logo.svg";
}
