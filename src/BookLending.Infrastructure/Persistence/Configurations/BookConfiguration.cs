using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BookLending.Domain.Entities;

namespace BookLending.Infrastructure.Persistence.Configurations;

public sealed class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("Books");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.Author)
            .IsRequired()
            .HasMaxLength(120);

        // ISBN-13 is 13 characters once the separators are stripped; the slack covers ISBN-10 and typos.
        builder.Property(b => b.Isbn)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(b => b.Genre)
            .HasMaxLength(60);

        builder.Property(b => b.AddedAtUtc)
            .IsRequired();

        builder.HasIndex(b => b.Isbn)
            .IsUnique()
            .HasDatabaseName("UX_Books_Isbn");

        builder.HasIndex(b => b.Author)
            .HasDatabaseName("IX_Books_Author");

        // Loans is exposed as a read-only collection, so EF has to go through the backing field.
        builder.Metadata.FindNavigation(nameof(Book.Loans))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
