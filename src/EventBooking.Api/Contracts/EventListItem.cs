namespace EventBooking.Api.Contracts;

public record EventListItem(Guid Id, string Name, DateTimeOffset Date, string Venue);
