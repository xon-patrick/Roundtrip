using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApp.Database.Entities;

namespace WebApp.Database.EntityConfigurations;

public class TripEventConfiguration : IEntityTypeConfiguration<TripEvent>
{
    public void Configure(EntityTypeBuilder<TripEvent> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).IsRequired();
        builder.Property(e => e.Title).IsRequired().HasMaxLength(255);
        builder.Property(e => e.Location).IsRequired().HasMaxLength(255);
        // The local time at the destination, so no time zone conversion.
        builder.Property(e => e.StartsAt).IsRequired().HasColumnType("timestamp without time zone");
        builder.Property(e => e.EstimatedCost).HasPrecision(12, 2);
        builder.HasOne(e => e.Trip)
            .WithMany(t => t.Events)
            .HasForeignKey(e => e.TripId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
