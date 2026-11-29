using CountryDocumentSubmission.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace CountryDocumentSubmission.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Country> Countries { get; }
    DbSet<UserCountryRole> UserCountryRoles { get; }
    DbSet<Submission> Submissions { get; }
    DbSet<DocumentMetadata> Documents { get; }
    DbSet<SubmissionAudit> Audits { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
