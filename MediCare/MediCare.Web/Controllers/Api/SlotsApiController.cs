using MediCare.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers.Api;

[ApiController]
[Route("api/slots")]
public class SlotsApiController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public SlotsApiController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int doctorId, [FromQuery] DateOnly date, [FromQuery] int? serviceId = null, CancellationToken cancellationToken = default)
    {
        if (doctorId <= 0)
            return BadRequest(new { error = "doctorId is required." });

        try
        {
            var slots = await _appointmentService.GetSlotsAsync(doctorId, date, serviceId, cancellationToken);
            return Ok(slots.Select(s => new
            {
                startAt = s.StartAt.ToString("yyyy-MM-ddTHH:mm"),
                endAt = s.EndAt.ToString("yyyy-MM-ddTHH:mm"),
                label = s.StartAt.ToString("HH:mm"),
                isAvailable = s.IsAvailable
            }));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
