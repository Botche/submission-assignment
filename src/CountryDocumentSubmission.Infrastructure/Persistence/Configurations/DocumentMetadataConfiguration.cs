using CountryDocumentSubmission.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountryDocumentSubmission.Infrastructure.Persistence.Configurations;

internal sealed class DocumentMetadataConfiguration : IEntityTypeConfiguration<DocumentMetadata>
{
    public void Configure(EntityTypeBuilder<DocumentMetadata> b)
    {
        b.Property(d => d.FileName).HasMaxLength(255);
        b.Property(d => d.ContentType).HasMaxLength(100);
        b.Property(d => d.Sha256).HasMaxLength(64);
        b.Property(d => d.BlobLocation).HasMaxLength(500);

        b.HasOne<Submission>()
            .WithMany()
            .HasForeignKey(d => d.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>()
            .WithMany()
            .HasForeignKey(d => d.UploadedById)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(d => new { d.SubmissionId, d.Version }).IsUnique();
    }
}
