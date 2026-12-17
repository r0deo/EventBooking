using EventBooking.Api.Contracts;
using EventBooking.Api.Data;
using EventBooking.Api.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Api.Services.SeatService;

public class EfSeatService(AppDbContext db, TimeProvider timeProvider) : ISeatService
{
    public async Task<IReadOnlyList<SeatAvailability>?> GetSeatMapAsync(Guid eventId, CancellationToken ct)
    {
        // Part 1: does the event exist?
        var eventExists = await db.Events.AnyAsync(e => e.Id == eventId, ct);
        if (!eventExists)
        {
            return null;
        }

        // Part 2: read the seats
        var now = timeProvider.GetUtcNow();

        return await db.EventSeats
            .AsNoTracking()
            .Where(es => es.EventId == eventId)
            .OrderBy(es => es.Seat.Label)
            .Select(es => new SeatAvailability(
                es.Id,
                es.Seat.Label,
                es.Price,
                // Part 3: an expired hold counts as available
                es.Status == EventSeatStatus.Held && es.HoldExpiresAt <= now
                    ? EventSeatStatus.Available
                    : es.Status))
            .ToListAsync(ct);
    }
}
