using EventBooking.Api.Contracts;
using EventBooking.Api.Services.SeatService;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.Api.Controllers;

[ApiController]
[Route("api/events/{eventId:guid}/seats")]
public class SeatsController : ControllerBase
{
    private readonly ISeatService _seatService;

    public SeatsController(ISeatService seatService)
    {
        _seatService = seatService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SeatAvailability>>> GetSeatMap(Guid eventId, CancellationToken ct)
    {
        var seats = await _seatService.GetSeatMapAsync(eventId, ct);
        if (seats is null)
        {
            return NotFound();
        }

        return Ok(seats);
    }
}
