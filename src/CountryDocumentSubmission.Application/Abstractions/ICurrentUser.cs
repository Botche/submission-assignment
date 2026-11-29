using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Application.Abstractions;

/// <summary>The authenticated caller and the roles they hold per country.</summary>
public interface ICurrentUser
{
    int Id { get; }

    bool HasRole(int countryId, Role role);

    /// <summary>Countries where the user holds any role; used to scope reads.</summary>
    IReadOnlyCollection<int> CountryIds { get; }
}
