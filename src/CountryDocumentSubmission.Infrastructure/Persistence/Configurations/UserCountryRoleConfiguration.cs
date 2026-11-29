using CountryDocumentSubmission.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountryDocumentSubmission.Infrastructure.Persistence.Configurations;

internal sealed class UserCountryRoleConfiguration : IEntityTypeConfiguration<UserCountryRole>
{
    public void Configure(EntityTypeBuilder<UserCountryRole> b)
    {
        b.Property(r => r.Role).HasConversion<string>().HasMaxLength(20);

        b.HasOne(r => r.User)
            .WithMany(u => u.CountryRoles)
            .HasForeignKey(r => r.UserId);
        b.HasOne(r => r.Country)
            .WithMany()
            .HasForeignKey(r => r.CountryId);

        b.HasIndex(r => new { r.UserId, r.CountryId, r.Role }).IsUnique();
    }
}
