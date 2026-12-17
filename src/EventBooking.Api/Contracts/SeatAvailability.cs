using EventBooking.Api.Entities.Enums;

namespace EventBooking.Api.Contracts;

public record SeatAvailability(Guid EventSeatId, string Label, decimal Price, EventSeatStatus Status);
