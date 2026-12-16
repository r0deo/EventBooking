using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EventBooking.Api.Contracts;
using EventBooking.Api.Data;
using EventBooking.Api.Entities;
using EventBooking.Api.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace EventBooking.Api.Tests.Events;

// All tests in this class share one database, so each test checks only the rows it created.
[Collection(ApiCollection.Name)]
public class EventsEndpointTests(ApiFactory factory)
{
    [Fact]
    public async Task GetEvents_ReturnsUpcoming_AndNotPast()
    {
        // Arrange
        var now = factory.Time.GetUtcNow();
        var venue = new Venue { Name = "Test Hall", Location = "Baghdad", Capacity = 10 };
        var past = new Event { Name = "Past", Currency = "IQD", StartDate = now.AddDays(-1), Venue = venue };
        var upcoming = new Event { Name = "Upcoming", Currency = "IQD", StartDate = now.AddDays(1), Venue = venue };

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Events.AddRange(past, upcoming);
            await db.SaveChangesAsync();
        }

        // Act
        var client = factory.CreateClient();
        var events = await client.GetFromJsonAsync<List<EventListItem>>("/api/events");

        // Assert
        Assert.NotNull(events);
        Assert.Contains(events, e => e.Id == upcoming.Id);
        Assert.DoesNotContain(events, e => e.Id == past.Id);
    }

    [Fact]
    public async Task GetEventById_Unknown_Returns404()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/events/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetEventById_Existing_Returns200()
    {
        var concert = await factory.AddEventAsync("Existing Event", factory.Time.GetUtcNow().AddDays(5));
        var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/events/{concert.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var item = await response.Content.ReadFromJsonAsync<EventListItem>();
        Assert.NotNull(item);
        Assert.Equal("Existing Event", item.Name);
        Assert.Equal("Test Hall", item.Venue);
    }

    // The {id:guid} route constraint rejects the value before the controller runs.
    [Fact]
    public async Task GetEventById_NotAGuid_Returns404()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/events/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetEvents_ReturnsSoonestFirst()
    {
        var now = factory.Time.GetUtcNow();
        // Inserted out of order on purpose.
        var third = await factory.AddEventAsync("Third", now.AddDays(3));
        var first = await factory.AddEventAsync("First", now.AddDays(1));
        var second = await factory.AddEventAsync("Second", now.AddDays(2));
        var mine = new HashSet<Guid> { first.Id, second.Id, third.Id };

        var events = await GetEventsAsync();

        var order = events.Where(e => mine.Contains(e.Id)).Select(e => e.Id).ToArray();
        Assert.Equal(new[] { first.Id, second.Id, third.Id }, order);
    }

    // Boundary: the filter is StartDate > now, so an event starting right now is no longer upcoming.
    [Fact]
    public async Task GetEvents_EventStartingExactlyNow_IsNotUpcoming()
    {
        var startingNow = await factory.AddEventAsync("Starting Now", factory.Time.GetUtcNow());

        var events = await GetEventsAsync();

        Assert.DoesNotContain(events, e => e.Id == startingNow.Id);
    }

    // Proves "now" is read on every request, not cached when the app starts.
    // Moves the clock shared by every test in the collection; the other tests compute their dates from the clock, so they are unaffected.
    [Fact]
    public async Task GetEvents_WhenClockPassesStart_EventDisappears()
    {
        var soon = await factory.AddEventAsync("Soon", factory.Time.GetUtcNow().AddHours(1));
        Assert.Contains(await GetEventsAsync(), e => e.Id == soon.Id);

        factory.Time.Advance(TimeSpan.FromHours(2));

        Assert.DoesNotContain(await GetEventsAsync(), e => e.Id == soon.Id);
    }

    // Clients depend on these exact JSON names; renaming a record property would silently break them.
    [Fact]
    public async Task GetEventById_ResponseHasExpectedJsonFields()
    {
        var item = await factory.AddEventAsync("Contract Event", factory.Time.GetUtcNow().AddDays(4));

        var json = await factory.CreateClient().GetStringAsync($"/api/events/{item.Id}");

        using var document = JsonDocument.Parse(json);
        var fields = document.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "date", "id", "name", "venue" }, fields);
    }

    private async Task<List<EventListItem>> GetEventsAsync()
    {
        var events = await factory.CreateClient().GetFromJsonAsync<List<EventListItem>>("/api/events");
        Assert.NotNull(events);
        return events;
    }
}
