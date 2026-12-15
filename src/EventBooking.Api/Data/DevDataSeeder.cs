using EventBooking.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Api.Data;

public static class DevDataSeeder
{
    private const int SeatCount = 10;
    private const decimal SeatPrice = 10_000m;

    public static async Task SeedAsync(AppDbContext db, TimeProvider time)
    {
         if (await db.Venues.AnyAsync())
            return;

         var now = time.GetUtcNow();

         var venue = new Venue
        {
            Name = "Baghdad Conference Hall",
            Location = "Baghdad",
            Capacity = SeatCount
        };

         for (var i = 1; i <= SeatCount; i++)
        {
            venue.Seats.Add(new Seat { Label = $"A{i}" });
        }

         venue.Events.Add(new Event { Name = "Baghdad Jazz Night", Currency = "IQD", StartDate = now.AddDays(-7) });
        venue.Events.Add(new Event { Name = "Baghdad Tech Meetup", Currency = "IQD", StartDate = now.AddDays(30) });
        venue.Events.Add(new Event { Name = "Baghdad Startup Forum", Currency = "IQD", StartDate = now.AddDays(60) });

         foreach (var ev in venue.Events)
        {
            foreach (var seat in venue.Seats)
            {
                ev.EventSeats.Add(new EventSeat { Seat = seat, Price = SeatPrice });
            }
        }

         db.Venues.Add(venue);
        await db.SaveChangesAsync();
    }
}
