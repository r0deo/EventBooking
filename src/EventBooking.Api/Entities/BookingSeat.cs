namespace EventBooking.Api.Entities;
 
public class BookingSeat
{
    public Guid Id {get; set;}

    public Booking? Booking {get; set;}
    public Guid BookingId {get; set;}

    public EventSeat? EventSeat {get; set;}
    public Guid EventSeatId {get; set;}
}