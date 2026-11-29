using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Application.Abstractions;

public interface ICurrentUser
{
    Guid Id { get; }

    bool HasRole(Guid countryId, Role role);

    IReadOnlyCollection<Guid> CountryIds { get; }
}
