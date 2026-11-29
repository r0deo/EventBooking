using EventBooking.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventBooking.Api.Data.Configurations;

public class SeatConfiguration : IEntityTypeConfiguration<Seat>
{
    public void Configure(EntityTypeBuilder<Seat> builder)
    {
        builder.Property(s => s.Label).HasMaxLength(10).IsRequired();

        // VenueId comes first so the same index also serves "all seats in a venue".
        builder.HasIndex(s => new { s.VenueId, s.Label }).IsUnique();

        builder.HasOne(s => s.Venue)
            .WithMany(v => v.Seats)
            .HasForeignKey(s => s.VenueId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
