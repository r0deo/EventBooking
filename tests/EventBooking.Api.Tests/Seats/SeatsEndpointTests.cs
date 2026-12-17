using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EventBooking.Api.Contracts;
using EventBooking.Api.Data;
using EventBooking.Api.Entities;
using EventBooking.Api.Entities.Enums;
using EventBooking.Api.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace EventBooking.Api.Tests.Seats;

// Integration tests: the expired-hold rule and the 404 check run as SQL, so they need a real database.
[Collection(ApiCollection.Name)]
public class SeatsEndpointTests(ApiFactory factory)
{
    // The API sends enums as names, so the test client must read them the same way.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task GetSeatMap_UnknownEvent_Returns404()
    {
        var response = await factory.CreateClient().GetAsync($"/api/events/{Guid.NewGuid()}/seats");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetSeatMap_NotAGuid_Returns404()
    {
        var response = await factory.CreateClient().GetAsync("/api/events/not-a-guid/seats");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // null vs empty list: an existing event with no seats is 200 [], not 404.
    [Fact]
    public async Task GetSeatMap_EventWithoutSeats_ReturnsEmptyList()
    {
        var ev = await factory.AddEventAsync("No Seats", factory.Time.GetUtcNow().AddDays(5));

        var seats = await GetSeatMapAsync(ev.Id);

        Assert.Empty(seats);
    }

    [Fact]
    public async Task GetSeatMap_ReturnsSeatsInNaturalOrder()
    {
        var eventId = await AddEventWithSeatsAsync(
            ("B1", EventSeatStatus.Available, null),
            ("A10", EventSeatStatus.Available, null),
            ("A2", EventSeatStatus.Available, null),
            ("A1", EventSeatStatus.Available, null));

        var seats = await GetSeatMapAsync(eventId);

        Assert.Equal(["A1", "A2", "A10", "B1"], seats.Select(s => s.Label));
    }

    [Fact]
    public async Task GetSeatMap_ReturnsLabelPriceAndStatus()
    {
        var eventId = await AddEventWithSeatsAsync(("A1", EventSeatStatus.Booked, null));

        var seat = Assert.Single(await GetSeatMapAsync(eventId));

        Assert.Equal("A1", seat.Label);
        Assert.Equal(10_000m, seat.Price);
        Assert.Equal(EventSeatStatus.Booked, seat.Status);
    }

    [Fact]
    public async Task GetSeatMap_ExpiredHold_IsReportedAsAvailable()
    {
        var now = factory.Time.GetUtcNow();
        var eventId = await AddEventWithSeatsAsync(
            ("A1", EventSeatStatus.Held, now.AddMinutes(-1)),   // expired a minute ago
            ("A2", EventSeatStatus.Held, now.AddMinutes(5)));   // still held

        var seats = await GetSeatMapAsync(eventId);

        Assert.Equal(EventSeatStatus.Available, seats.Single(s => s.Label == "A1").Status);
        Assert.Equal(EventSeatStatus.Held, seats.Single(s => s.Label == "A2").Status);
    }

    // Boundary: the rule is HoldExpiresAt <= now, so a hold ending exactly now is already released.
    [Fact]
    public async Task GetSeatMap_HoldExpiringExactlyNow_IsReportedAsAvailable()
    {
        var eventId = await AddEventWithSeatsAsync(("A1", EventSeatStatus.Held, factory.Time.GetUtcNow()));

        var seat = Assert.Single(await GetSeatMapAsync(eventId));

        Assert.Equal(EventSeatStatus.Available, seat.Status);
    }

    // A Booked seat is never released by time, even if an old hold expiry is still stored.
    [Fact]
    public async Task GetSeatMap_BookedSeatWithPastExpiry_StaysBooked()
    {
        var eventId = await AddEventWithSeatsAsync(
            ("A1", EventSeatStatus.Booked, factory.Time.GetUtcNow().AddMinutes(-30)));

        var seat = Assert.Single(await GetSeatMapAsync(eventId));

        Assert.Equal(EventSeatStatus.Booked, seat.Status);
    }

    [Fact]
    public async Task GetSeatMap_ReturnsOnlySeatsOfThatEvent()
    {
        var first = await AddEventWithSeatsAsync(("A1", EventSeatStatus.Available, null));
        var second = await AddEventWithSeatsAsync(
            ("A1", EventSeatStatus.Available, null),
            ("A2", EventSeatStatus.Available, null));

        Assert.Single(await GetSeatMapAsync(first));
        Assert.Equal(2, (await GetSeatMapAsync(second)).Count);
    }

    // Clients read "Available", not 1: the JsonStringEnumConverter is registered globally.
    [Fact]
    public async Task GetSeatMap_SendsStatusAsText()
    {
        var eventId = await AddEventWithSeatsAsync(("A1", EventSeatStatus.Available, null));

        var json = await factory.CreateClient().GetStringAsync($"/api/events/{eventId}/seats");

        using var document = JsonDocument.Parse(json);
        var status = document.RootElement[0].GetProperty("status");
        Assert.Equal(JsonValueKind.String, status.ValueKind);
        Assert.Equal("Available", status.GetString());
    }

    private async Task<List<SeatAvailability>> GetSeatMapAsync(Guid eventId)
    {
        var seats = await factory.CreateClient()
            .GetFromJsonAsync<List<SeatAvailability>>($"/api/events/{eventId}/seats", Json);
        Assert.NotNull(seats);
        return seats;
    }

    // A new venue and event per call, so seat labels and rows never mix between tests.
    private async Task<Guid> AddEventWithSeatsAsync(
        params (string Label, EventSeatStatus Status, DateTimeOffset? HoldExpiresAt)[] seats)
    {
        var venue = new Venue { Name = "Seat Map Hall", Location = "Baghdad", Capacity = seats.Length };
        var ev = new Event
        {
            Name = "Seat Map Event",
            Currency = "IQD",
            StartDate = factory.Time.GetUtcNow().AddDays(7),
            Venue = venue
        };

        foreach (var (label, status, holdExpiresAt) in seats)
        {
            ev.EventSeats.Add(new EventSeat
            {
                Seat = new Seat { Label = label, Venue = venue },
                Price = 10_000m,
                Status = status,
                HoldExpiresAt = holdExpiresAt
            });
        }

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Events.Add(ev);
        await db.SaveChangesAsync();
        return ev.Id;
    }
}
