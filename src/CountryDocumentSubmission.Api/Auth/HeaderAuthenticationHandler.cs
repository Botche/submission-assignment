using System.Security.Claims;
using System.Text.Encodings.Web;
using CountryDocumentSubmission.Application.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CountryDocumentSubmission.Api.Auth;

// Development only: trusts the X-User-Id header. In production this handler is replaced by JWT/OIDC.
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
