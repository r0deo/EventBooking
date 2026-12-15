using EventBooking.Api.Contracts;
using EventBooking.Api.Services.EventService;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.Api.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    [HttpGet]
    // ASP.NET Core binds ct to the request; it is cancelled if the client disconnects.
    public async Task<ActionResult<IReadOnlyList<EventListItem>>> GetEvents(CancellationToken ct)
    {
        var events = await _eventService.GetUpcomingAsync(ct);
        return Ok(events);
    }

    // The guid constraint matches only route values that can be parsed as a Guid.
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventListItem>> GetEventById(Guid id, CancellationToken ct)
    {
        var eventItem = await _eventService.GetByIdAsync(id, ct);
        if (eventItem is null)
        {
            return NotFound();
        }

        return Ok(eventItem);
    }
}
