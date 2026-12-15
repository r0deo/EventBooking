namespace EventBooking.Api.Entities;

using EventBooking.Api.Entities.Enums;

public class Booking
{
    public Guid Id { get; set; }

    public Event Event { get; set; } = null!;
    public Guid EventId { get; set; }

    public User User { get; set; } = null!;
    public Guid UserId { get; set; }

    public required string Currency { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; }

    // One booking contains many seats (a group booking of 4 seats = 4 BookingSeat rows).
    public List<BookingSeat> BookingSeats { get; set; } = [];
}
