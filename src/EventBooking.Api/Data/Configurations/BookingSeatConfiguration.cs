using EventBooking.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventBooking.Api.Data.Configurations;

public class BookingSeatConfiguration : IEntityTypeConfiguration<BookingSeat>
{
    public void Configure(EntityTypeBuilder<BookingSeat> builder)
    {
        builder.Property(bs => bs.Price).HasPrecision(18, 2);

        builder.HasIndex(bs => new { bs.BookingId, bs.EventSeatId }).IsUnique();

        builder.HasOne(bs => bs.Booking)
            .WithMany(b => b.BookingSeats)
            .HasForeignKey(bs => bs.BookingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(bs => bs.EventSeat)
            .WithMany()
            .HasForeignKey(bs => bs.EventSeatId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
