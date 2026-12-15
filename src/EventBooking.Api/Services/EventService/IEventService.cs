using EventBooking.Api.Contracts;

namespace EventBooking.Api.Services.EventService;

public interface IEventService
{
    // Return only events whose start time is still in the future, soonest first.
    Task<IReadOnlyList<EventListItem>> GetUpcomingAsync(CancellationToken ct);
    Task<EventListItem?> GetByIdAsync(Guid id, CancellationToken ct);
}
