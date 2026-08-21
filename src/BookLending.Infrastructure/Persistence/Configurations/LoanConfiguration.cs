using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BookLending.Domain.Entities;

namespace BookLending.Infrastructure.Persistence.Configurations;

public sealed class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.BorrowedAtUtc)
            .IsRequired();

        builder.Property(l => l.DueAtUtc)
            .IsRequired();

        builder.Property(l => l.RenewalCount)
            .IsRequired();

        builder.Property(l => l.RowVersion)
            .IsRowVersion();

        builder.HasOne(l => l.Book)
            .WithMany(b => b.Loans)
            .HasForeignKey(l => l.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.Member)
            .WithMany(m => m.Loans)
            .HasForeignKey(l => l.MemberId)
            .OnDelete(DeleteBehavior.Restrict);

        // "A book on loan cannot be borrowed again" is enforced in the service layer, where it can
        // produce a decent error message - but it is also enforced here, because a unique index over
        // the open loans is the only thing that survives two requests arriving at the same instant.
        builder.HasIndex(l => l.BookId)
            .IsUnique()
            .HasFilter("[ReturnedAtUtc] IS NULL")
            .HasDatabaseName("UX_Loans_ActiveBook");

        // Counting a member's open loans and listing their history are the two hot queries.
        builder.HasIndex(l => new { l.MemberId, l.ReturnedAtUtc })
            .HasDatabaseName("IX_Loans_Member_Returned");

        // Sweeping for overdue loans scans by due date.
        builder.HasIndex(l => l.DueAtUtc)
            .HasDatabaseName("IX_Loans_DueAt");
    }
}
