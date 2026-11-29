using CountryDocumentSubmission.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountryDocumentSubmission.Infrastructure.Persistence.Configurations;

internal sealed class SubmissionAuditConfiguration : IEntityTypeConfiguration<SubmissionAudit>
{
    public void Configure(EntityTypeBuilder<SubmissionAudit> b)
    {
        b.ToTable("SubmissionAudits");
        b.Property(a => a.Action).HasConversion<string>().HasMaxLength(30);
        b.Property(a => a.FromStatus).HasConversion<string>().HasMaxLength(20);
        b.Property(a => a.ToStatus).HasConversion<string>().HasMaxLength(20);
        b.Property(a => a.Comment).HasMaxLength(2000);

        b.HasOne<Submission>()
            .WithMany()
            .HasForeignKey(a => a.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<DocumentMetadata>()
            .WithMany()
            .HasForeignKey(a => a.DocumentId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>()
            .WithMany()
            .HasForeignKey(a => a.ActorId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>()
            .WithMany()
            .HasForeignKey(a => a.ReviewerId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(a => a.SubmissionId);
    }
}
