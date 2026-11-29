using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CountryDocumentSubmission.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<UserCountryRole> UserCountryRoles => Set<UserCountryRole>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<DocumentMetadata> Documents => Set<DocumentMetadata>();
    public DbSet<SubmissionAudit> Audits => Set<SubmissionAudit>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // SQLite cannot sort or compare DateTimeOffset natively; store it as a sortable long.
        builder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        SeedData.Apply(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // SQLite has no rowversion type, so refresh the concurrency token on every change.
        foreach (var entry in ChangeTracker.Entries<Submission>())
        {
            if (entry.State == EntityState.Modified) entry.Entity.RowVersion = Guid.NewGuid();
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
