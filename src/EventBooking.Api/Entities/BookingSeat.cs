namespace EventBooking.Api.Entities;

public class BookingSeat
{
    public Guid Id { get; set; }

    public Booking Booking { get; set; } = null!;
    public Guid BookingId { get; set; }

    public EventSeat EventSeat { get; set; } = null!;
    public Guid EventSeatId { get; set; }

    // Price captured at booking time.
    public decimal Price { get; set; }
}