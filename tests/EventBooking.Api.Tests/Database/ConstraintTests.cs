using EventBooking.Api.Data;
using EventBooking.Api.Entities;
using EventBooking.Api.Entities.Enums;
using EventBooking.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventBooking.Api.Tests.Database;

// Each test proves one rule from the entity configurations is enforced by SQL Server itself.
[Collection(ApiCollection.Name)]
public class ConstraintTests(ApiFactory factory)
{
    [Fact]
    public async Task DuplicateSeatLabel_InSameVenue_ThrowsDbUpdateException()
    {
        var venue = new Venue { Name = "Test Hall", Location = "Baghdad", Capacity = 10 };

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Seats.AddRange(new Seat { Label = "A1", Venue = venue }, new Seat { Label = "A1", Venue = venue });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    // The unique index is (VenueId, Label), not Label alone: every hall can have its own A1.
    [Fact]
    public async Task SameSeatLabel_InDifferentVenues_IsAllowed()
    {
        var hallOne = new Venue { Name = "Hall One", Location = "Baghdad", Capacity = 10 };
        var hallTwo = new Venue { Name = "Hall Two", Location = "Basra", Capacity = 10 };

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Seats.AddRange(new Seat { Label = "A1", Venue = hallOne }, new Seat { Label = "A1", Venue = hallTwo });
        await db.SaveChangesAsync();

        Assert.Equal(2, await db.Seats.CountAsync(s => s.VenueId == hallOne.Id || s.VenueId == hallTwo.Id));
    }

    // SQL Server's default collation is case-insensitive, so "Sara@x" and "SARA@X" count as the same email.
    [Fact]
    public async Task DuplicateEmail_IgnoringCase_ThrowsDbUpdateException()
    {
        var email = $"sara.{Guid.NewGuid():N}@example.com";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(new User { Name = "Sara", Email = email });
            await db.SaveChangesAsync();
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(new User { Name = "Sara Again", Email = email.ToUpperInvariant() });

            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    // Restrict, not Cascade: deleting a venue that still has events fails and deletes nothing.
    [Fact]
    public async Task DeleteVenue_WithEvents_IsRejected_AndEventSurvives()
    {
        var ev = await factory.AddEventAsync("Keep Me", factory.Time.GetUtcNow().AddDays(10));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var venue = await db.Venues.SingleAsync(v => v.Id == ev.VenueId);
            db.Venues.Remove(venue);

            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.Events.AnyAsync(e => e.Id == ev.Id));
        }
    }

    // Sarah's booking expired, then Ahmed booked the same seat: both receipts must be kept,
    // which is why EventSeatId alone must NOT be unique in BookingSeats.
    [Fact]
    public async Task SameEventSeat_InTwoBookings_IsAllowed()
    {
        var eventSeat = await factory.AddEventSeatAsync();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var expired = NewBooking(eventSeat.EventId, NewUser("Sarah"), BookingStatus.Expired);
        expired.BookingSeats.Add(new BookingSeat { EventSeatId = eventSeat.Id, Price = 10_000m });
        var confirmed = NewBooking(eventSeat.EventId, NewUser("Ahmed"), BookingStatus.Confirmed);
        confirmed.BookingSeats.Add(new BookingSeat { EventSeatId = eventSeat.Id, Price = 10_000m });
        db.Bookings.AddRange(expired, confirmed);
        await db.SaveChangesAsync();

        Assert.Equal(2, await db.BookingSeats.CountAsync(bs => bs.EventSeatId == eventSeat.Id));
    }

    [Fact]
    public async Task SameEventSeat_TwiceInOneBooking_ThrowsDbUpdateException()
    {
        var eventSeat = await factory.AddEventSeatAsync();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var booking = NewBooking(eventSeat.EventId, NewUser("Sarah"), BookingStatus.Pending);
        booking.BookingSeats.Add(new BookingSeat { EventSeatId = eventSeat.Id, Price = 10_000m });
        booking.BookingSeats.Add(new BookingSeat { EventSeatId = eventSeat.Id, Price = 10_000m });
        db.Bookings.Add(booking);

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    // Unique email per call, so users from different tests never collide.
    private static User NewUser(string name) =>
        new() { Name = name, Email = $"{name.ToLowerInvariant()}.{Guid.NewGuid():N}@example.com" };

    private Booking NewBooking(Guid eventId, User user, BookingStatus status) =>
        new() { EventId = eventId, User = user, Currency = "IQD", Status = status, CreatedAt = factory.Time.GetUtcNow() };
}
