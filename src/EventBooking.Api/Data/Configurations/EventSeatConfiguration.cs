using EventBooking.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventBooking.Api.Data.Configurations;

public class EventSeatConfiguration : IEntityTypeConfiguration<EventSeat>
{
    public void Configure(EntityTypeBuilder<EventSeat> builder)
    {
        // SQL Server bumps this on every update; EF rejects a save made with a stale value.
        builder.Property(es => es.RowVersion).IsRowVersion();

        builder.Property(es => es.Price).HasPrecision(18, 2);
        builder.Property(es => es.Status).HasConversion<string>().HasMaxLength(20);

        // Each physical seat is offered at most once per event.
        builder.HasIndex(es => new { es.EventId, es.SeatId }).IsUnique();

        builder.HasOne(es => es.Event)
            .WithMany(e => e.EventSeats)
            .HasForeignKey(es => es.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(es => es.Seat)
            .WithMany(s => s.EventSeats)
            .HasForeignKey(es => es.SeatId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(es => es.HeldByUser)
            .WithMany()
            .HasForeignKey(es => es.HeldByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
