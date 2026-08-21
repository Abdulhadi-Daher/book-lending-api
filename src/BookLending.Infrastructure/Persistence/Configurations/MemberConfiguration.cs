using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BookLending.Domain.Entities;

namespace BookLending.Infrastructure.Persistence.Configurations;

public sealed class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.ToTable("Members");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.FullName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(m => m.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(m => m.MembershipNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(m => m.JoinedAtUtc)
            .IsRequired();

        builder.Property(m => m.IsActive)
            .IsRequired();

        builder.HasIndex(m => m.Email)
            .IsUnique()
            .HasDatabaseName("UX_Members_Email");

        builder.HasIndex(m => m.MembershipNumber)
            .IsUnique()
            .HasDatabaseName("UX_Members_MembershipNumber");

        builder.Metadata.FindNavigation(nameof(Member.Loans))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
