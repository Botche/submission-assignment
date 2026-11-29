using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Application.Abstractions;

public interface ICurrentUser
{
    int Id { get; }

    bool HasRole(int countryId, Role role);

    IReadOnlyCollection<int> CountryIds { get; }
}
