using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApp.Database.Entities;

namespace WebApp.Database.EntityConfigurations;

public class ExpenseShareConfiguration : IEntityTypeConfiguration<ExpenseShare>
{
    public void Configure(EntityTypeBuilder<ExpenseShare> builder)
    {
        builder.HasKey(e => new { e.ExpenseId, e.UserId });
        builder.Property(e => e.Amount).IsRequired().HasPrecision(12, 2);
        // A percentage is at most 100.00 and has the same two decimals as the money values.
        builder.Property(e => e.Percentage).HasPrecision(5, 2);
        builder.HasOne(e => e.Expense)
            .WithMany(x => x.Shares)
            .HasForeignKey(e => e.ExpenseId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
