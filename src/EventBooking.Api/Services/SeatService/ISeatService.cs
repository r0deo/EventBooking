using EventBooking.Api.Contracts;

namespace EventBooking.Api.Services.SeatService;

public interface ISeatService
{
    // Returns null when the event does not exist.
    Task<IReadOnlyList<SeatAvailability>?> GetSeatMapAsync(Guid eventId, CancellationToken ct);
}
