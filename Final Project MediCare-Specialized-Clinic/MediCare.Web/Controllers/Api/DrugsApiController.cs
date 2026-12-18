using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers.Api;

[ApiController]
[Route("api/drugs")]
public class DrugsApiController : ControllerBase
{
    private readonly IVisitService _visitService;

    public DrugsApiController(IVisitService visitService)
    {
        _visitService = visitService;
    }

    [HttpGet("brands")]
    public async Task<IActionResult> GetBrands([FromQuery] string term = "", [FromQuery] int take = 20, CancellationToken cancellationToken = default)
        => Ok(await _visitService.SearchBrandsAsync(term, Math.Clamp(take, 1, 50), cancellationToken));

    [HttpGet("forms")]
    public async Task<IActionResult> GetForms([FromQuery] int brandId, CancellationToken cancellationToken = default)
    {
        if (brandId <= 0) return BadRequest(new { error = "brandId is required." });
        return Ok(await _visitService.GetDosageFormsForBrandAsync(brandId, cancellationToken));
    }

    [HttpGet("options")]
    public async Task<IActionResult> GetOptions([FromQuery] int brandId, [FromQuery] int dosageFormId, [FromQuery] int? doctorId = null, CancellationToken cancellationToken = default)
    {
        if (brandId <= 0 || dosageFormId <= 0)
            return BadRequest(new { error = "brandId and dosageFormId are required." });

        return Ok(await _visitService.GetDrugsForBrandAndFormAsync(brandId, dosageFormId, doctorId, cancellationToken));
    }

    [Authorize(Roles = $"{AppRoles.Doctor},{AppRoles.Admin}")]
    [HttpPost("custom")]
    public async Task<IActionResult> AddCustom([FromBody] QuickAddCustomDrugDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.BrandNameEn) || dto.DosageFormId <= 0)
            return BadRequest(new { error = "BrandNameEn and DosageFormId are required." });

        return Ok(await _visitService.QuickAddCustomDrugAsync(dto, cancellationToken));
    }
}
