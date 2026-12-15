namespace EventBooking.Api.Entities;

using EventBooking.Api.Entities.Enums;

public class EventSeat
{
    public Guid Id { get; set; }

    public Event Event { get; set; } = null!;
    public Guid EventId { get; set; }

    public Seat Seat { get; set; } = null!;
    public Guid SeatId { get; set; }

    public decimal Price { get; set; }
    public EventSeatStatus Status { get; set; } = EventSeatStatus.Available;
    public byte[] RowVersion { get; set; } = [];


    public DateTimeOffset? HoldExpiresAt { get; set; }
    public User? HeldByUser { get; set; }
    public Guid? HeldByUserId { get; set; }
}