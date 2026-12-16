using EventBooking.Api.Data;
using EventBooking.Api.Entities;
using EventBooking.Api.Entities.Enums;
using EventBooking.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventBooking.Api.Tests.Database;

[Collection(ApiCollection.Name)]
public class EventSeatTests(ApiFactory factory)
{
    // The database itself refuses the same seat twice for one event, even if our code has a bug.
    [Fact]
    public async Task DuplicateEventSeat_ThrowsDbUpdateException()
    {
        var original = await factory.AddEventSeatAsync();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.EventSeats.Add(new EventSeat { EventId = original.EventId, SeatId = original.SeatId, Price = 10_000m });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    // Two people press the same seat at the same moment: only the first save may win.
    [Fact]
    public async Task ConcurrentHold_SecondSave_ThrowsDbUpdateConcurrencyException()
    {
        var seat = await factory.AddEventSeatAsync();
        using var scopeA = factory.Services.CreateScope();
        using var scopeB = factory.Services.CreateScope();
        var dbA = scopeA.ServiceProvider.GetRequiredService<AppDbContext>();
        var dbB = scopeB.ServiceProvider.GetRequiredService<AppDbContext>();

        // Both read the same RowVersion.
        var seatA = await dbA.EventSeats.SingleAsync(es => es.Id == seat.Id);
        var seatB = await dbB.EventSeats.SingleAsync(es => es.Id == seat.Id);

        seatA.Status = EventSeatStatus.Held;
        await dbA.SaveChangesAsync(); // Succeeds; SQL Server gives the row a new RowVersion.

        seatB.Status = EventSeatStatus.Held;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => dbB.SaveChangesAsync());
    }

    // HasConversion<string>() stores the name, and a new seat defaults to Available (never 0).
    [Fact]
    public async Task EventSeatStatus_IsStoredAsText_AndDefaultsToAvailable()
    {
        var seat = await factory.AddEventSeatAsync();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.Database
            .SqlQuery<string>($"SELECT [Status] AS [Value] FROM [EventSeats] WHERE [Id] = {seat.Id}")
            .SingleAsync();

        Assert.Equal("Available", stored);
    }
}
