using System.Security.Claims;
using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Api.Auth;

/// <summary>Adapts the authenticated ClaimsPrincipal to the Application layer's ICurrentUser.</summary>
public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly HashSet<(int CountryId, Role Role)> _roles;

    public HttpCurrentUser(IHttpContextAccessor accessor)
    {
        var principal = accessor.HttpContext?.User
                        ?? throw new InvalidOperationException("No HTTP context.");

        Id = int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)
                       ?? throw new InvalidOperationException("User is not authenticated."));

        _roles = principal.FindAll(HeaderAuthenticationHandler.CountryRoleClaim)
            .Select(c => c.Value.Split(':'))
            .Select(parts => (int.Parse(parts[0]), Enum.Parse<Role>(parts[1])))
            .ToHashSet();

        CountryIds = _roles.Select(r => r.CountryId).Distinct().ToArray();
    }

    public int Id { get; }

    public IReadOnlyCollection<int> CountryIds { get; }

    public bool HasRole(int countryId, Role role) => _roles.Contains((countryId, role));
}
