using EventBooking.Api.Data;
using EventBooking.Api.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace EventBooking.Api.Tests.Infrastructure;

// Saves fresh test rows through a short-lived scope, so the API and other scopes
// read them from the database rather than from a context that is still open.
public static class TestDataExtensions
{
    public static async Task<Event> AddEventAsync(this ApiFactory factory, string name, DateTimeOffset startDate)
    {
        var venue = new Venue { Name = "Test Hall", Location = "Baghdad", Capacity = 10 };
        var ev = new Event { Name = name, Currency = "IQD", StartDate = startDate, Venue = venue };

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Events.Add(ev);
        await db.SaveChangesAsync();
        return ev;
    }

    // A new venue each time, so seat label "A1" never collides between tests.
    public static async Task<EventSeat> AddEventSeatAsync(this ApiFactory factory)
    {
        var venue = new Venue { Name = "Test Hall", Location = "Baghdad", Capacity = 10 };
        var seat = new Seat { Label = "A1", Venue = venue };
        var ev = new Event
        {
            Name = "Seat Test",
            Currency = "IQD",
            StartDate = factory.Time.GetUtcNow().AddDays(7),
            Venue = venue
        };
        var eventSeat = new EventSeat { Event = ev, Seat = seat, Price = 10_000m };

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.EventSeats.Add(eventSeat);
        await db.SaveChangesAsync();
        return eventSeat;
    }
}
