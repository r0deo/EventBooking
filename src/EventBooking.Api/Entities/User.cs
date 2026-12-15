namespace EventBooking.Api.Entities;

using EventBooking.Api.Entities.Enums;

public class User
{
    public Guid Id { get; set; }

    public required string Name { get; set; }
    public required string Email { get; set; }

    public UserRole Role { get; set; } = UserRole.Customer;
    public List<Booking> Bookings { get; set; } = [];
}