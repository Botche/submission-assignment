using System.Security.Claims;
using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Api.Auth;

public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly HashSet<(Guid CountryId, Role Role)> _roles;

    public HttpCurrentUser(IHttpContextAccessor accessor)
    {
        var principal = accessor.HttpContext?.User
                        ?? throw new InvalidOperationException("No HTTP context.");

        Id = Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)
                       ?? throw new InvalidOperationException("User is not authenticated."));

        _roles = principal.FindAll(HeaderAuthenticationHandler.CountryRoleClaim)
            .Select(c => c.Value.Split(':'))
            .Select(parts => (Guid.Parse(parts[0]), Enum.Parse<Role>(parts[1])))
            .ToHashSet();

        CountryIds = _roles.Select(r => r.CountryId).Distinct().ToArray();
    }

    public Guid Id { get; }

    public IReadOnlyCollection<Guid> CountryIds { get; }

    public bool HasRole(Guid countryId, Role role) => _roles.Contains((countryId, role));
}
