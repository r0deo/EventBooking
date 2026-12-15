using EventBooking.Api.Contracts;
using EventBooking.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Api.Services.EventService;

public class EfEventService(AppDbContext db, TimeProvider timeProvider) : IEventService
{
    public async Task<IReadOnlyList<EventListItem>> GetUpcomingAsync(CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow();

        // Read-only query: no tracking, and Select loads only the columns the list needs.
        return await db.Events
            .AsNoTracking()
            .Where(e => e.StartDate > now)
            .OrderBy(e => e.StartDate)
            .Select(e => new EventListItem(e.Id, e.Name, e.StartDate, e.Venue.Name))
            .ToListAsync(ct);
    }

    public async Task<EventListItem?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await db.Events
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EventListItem(e.Id, e.Name, e.StartDate, e.Venue.Name))
            .FirstOrDefaultAsync(ct);
    }
}
