using CountryDocumentSubmission.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountryDocumentSubmission.Infrastructure.Persistence;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.Property(u => u.Name).HasMaxLength(200);
    }
}

internal sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> b)
    {
        b.Property(c => c.Code).HasMaxLength(2);
        b.Property(c => c.Name).HasMaxLength(100);
        b.HasIndex(c => c.Code).IsUnique();
    }
}

internal sealed class UserCountryRoleConfiguration : IEntityTypeConfiguration<UserCountryRole>
{
    public void Configure(EntityTypeBuilder<UserCountryRole> b)
    {
        b.Property(r => r.Role).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(r => new { r.UserId, r.CountryId, r.Role }).IsUnique();
        b.HasOne(r => r.User).WithMany(u => u.CountryRoles).HasForeignKey(r => r.UserId);
        b.HasOne(r => r.Country).WithMany().HasForeignKey(r => r.CountryId);
    }
}

internal sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> b)
    {
        b.Property(s => s.Title).HasMaxLength(300);
        b.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(s => s.RecipientName).HasMaxLength(300);
        b.Property(s => s.RowVersion).IsConcurrencyToken();

        b.HasOne(s => s.Country).WithMany().HasForeignKey(s => s.CountryId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(s => s.CreatedById).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(s => s.AssignedReviewerId).OnDelete(DeleteBehavior.Restrict);

        // Required reference to the current document version.
        b.HasOne<DocumentMetadata>().WithMany().HasForeignKey(s => s.DocumentId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(s => new { s.CountryId, s.Status });
    }
}

internal sealed class DocumentMetadataConfiguration : IEntityTypeConfiguration<DocumentMetadata>
{
    public void Configure(EntityTypeBuilder<DocumentMetadata> b)
    {
        b.ToTable("Documents");
        b.Property(d => d.FileName).HasMaxLength(255);
        b.Property(d => d.ContentType).HasMaxLength(100);
        b.Property(d => d.Sha256).HasMaxLength(64);
        b.Property(d => d.BlobLocation).HasMaxLength(500);

        // Nullable back-reference: null only between inserting the document and inserting its submission.
        b.HasOne<Submission>().WithMany().HasForeignKey(d => d.SubmissionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(d => d.UploadedById).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(d => new { d.SubmissionId, d.Version }).IsUnique();
    }
}

internal sealed class SubmissionAuditConfiguration : IEntityTypeConfiguration<SubmissionAudit>
{
    public void Configure(EntityTypeBuilder<SubmissionAudit> b)
    {
        b.ToTable("SubmissionAudits");
        b.Property(a => a.Action).HasConversion<string>().HasMaxLength(30);
        b.Property(a => a.FromStatus).HasConversion<string>().HasMaxLength(20);
        b.Property(a => a.ToStatus).HasConversion<string>().HasMaxLength(20);
        b.Property(a => a.Comment).HasMaxLength(2000);

        b.HasOne<Submission>().WithMany().HasForeignKey(a => a.SubmissionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<DocumentMetadata>().WithMany().HasForeignKey(a => a.DocumentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(a => a.ActorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(a => a.ReviewerId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(a => a.SubmissionId);
    }
}
