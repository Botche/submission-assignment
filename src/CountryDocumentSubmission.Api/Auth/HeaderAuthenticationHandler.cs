using System.Security.Claims;
using System.Text.Encodings.Web;
using CountryDocumentSubmission.Application.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CountryDocumentSubmission.Api.Auth;

/// <summary>
/// DEVELOPMENT ONLY. Trusts the X-User-Id header and loads the user's country roles from the database.
/// In production only this handler would be replaced (JWT/OIDC); authorization stays the same.
/// Roles are loaded on every request, so a revoked role takes effect immediately.
/// </summary>
public sealed class HeaderAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IAppDbContext db)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "XUserId";
    public const string HeaderName = "X-User-Id";
    public const string CountryRoleClaim = "country_role";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var header))
            return AuthenticateResult.NoResult();

        if (!int.TryParse(header, out var userId))
            return AuthenticateResult.Fail($"{HeaderName} must be an integer.");

        var user = await db.Users.AsNoTracking()
            .Include(u => u.CountryRoles)
            .SingleOrDefaultAsync(u => u.Id == userId, Context.RequestAborted);

        if (user is null)
            return AuthenticateResult.Fail("Unknown user.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name)
        };
        claims.AddRange(user.CountryRoles.Select(r => new Claim(CountryRoleClaim, $"{r.CountryId}:{r.Role}")));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName));
    }
}
