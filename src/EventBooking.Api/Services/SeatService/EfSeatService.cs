using EventBooking.Api.Contracts;
using EventBooking.Api.Data;
using EventBooking.Api.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Api.Services.SeatService;

public class EfSeatService(AppDbContext db, TimeProvider timeProvider) : ISeatService
{
    public async Task<IReadOnlyList<SeatAvailability>?> GetSeatMapAsync(Guid eventId, CancellationToken ct)
    {
         var eventExists = await db.Events.AnyAsync(e => e.Id == eventId, ct);
        if (!eventExists)
        {
            return null;
        }

         var now = timeProvider.GetUtcNow();

        var seats = await db.EventSeats
            .AsNoTracking()
            .Where(es => es.EventId == eventId)
            .Select(es => new SeatAvailability(
                es.Id,
                es.Seat.Label,
                es.Price,
                // An expired hold counts as available.
                es.Status == EventSeatStatus.Held && es.HoldExpiresAt <= now
                    ? EventSeatStatus.Available
                    : es.Status))
            .ToListAsync(ct);

        // Sorted in memory: SQL would order "A10" before "A2". One event's seat map is small.
        return [.. seats.OrderBy(s => s.Label, SeatLabelComparer.Instance)];
    }
}
