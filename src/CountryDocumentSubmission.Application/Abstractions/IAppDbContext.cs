using CountryDocumentSubmission.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CountryDocumentSubmission.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Country> Countries { get; }
    DbSet<UserCountryRole> UserCountryRoles { get; }
    DbSet<Submission> Submissions { get; }
    DbSet<DocumentMetadata> Documents { get; }
    DbSet<SubmissionAudit> Audits { get; }

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
