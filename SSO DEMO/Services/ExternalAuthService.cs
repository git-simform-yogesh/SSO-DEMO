using Microsoft.Extensions.Options;
using SSO_DEMO.Options;
using SSO_DEMO.Security;
using System.Security.Claims;

namespace SSO_DEMO.Services;

/// <summary>
/// Resolves Microsoft identities to the internal configured users, roles, and claims.
/// </summary>
public sealed class ExternalAuthService : IExternalAuthService
{
    private readonly ILogger<ExternalAuthService> _logger;
    private readonly IOptionsMonitor<AuthorizationCatalogOptions> _authorizationCatalog;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExternalAuthService"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="authorizationCatalog">The authorization catalog.</param>
    public ExternalAuthService(
        ILogger<ExternalAuthService> logger,
        IOptionsMonitor<AuthorizationCatalogOptions> authorizationCatalog)
    {
        _logger = logger;
        _authorizationCatalog = authorizationCatalog;
    }

    /// <inheritdoc />
    public Task<ExternalAuthenticationResult> AuthenticateWithMicrosoftAsync(ClaimsPrincipal externalPrincipal, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var email = GetEmail(externalPrincipal);
        if (string.IsNullOrWhiteSpace(email))
        {
            _logger.LogWarning("Microsoft sign-in failed because the identity did not contain an email claim.");
            return Task.FromResult(ExternalAuthenticationResult.Failed("The Microsoft account did not provide an email address."));
        }

        var catalog = _authorizationCatalog.CurrentValue;
        var normalizedEmail = Normalize(email);
        var matchedUser = catalog.Users.FirstOrDefault(user => Normalize(user.Email) == normalizedEmail);

        if (matchedUser is null)
        {
            _logger.LogInformation("Microsoft sign-in denied because no internal user matched email {Email}.", email);
            return Task.FromResult(ExternalAuthenticationResult.Failed("Your account is not authorized to access this application."));
        }

        if (!matchedUser.IsActive)
        {
            _logger.LogInformation("Microsoft sign-in denied because internal user {Email} is inactive.", email);
            return Task.FromResult(ExternalAuthenticationResult.Failed("Your account is currently inactive."));
        }

        var resolvedRoles = matchedUser.Roles.Count > 0
            ? matchedUser.Roles.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
            : new[] { catalog.DefaultRole };

        var claims = catalog.Roles
            .Where(role => resolvedRoles.Contains(role.Name, StringComparer.OrdinalIgnoreCase))
            .SelectMany(role => role.Claims)
            .Where(static claim => !string.IsNullOrWhiteSpace(claim))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var result = new ExternalAuthenticationResult
        {
            Succeeded = true,
            UserId = matchedUser.Id,
            Email = matchedUser.Email,
            DisplayName = string.IsNullOrWhiteSpace(matchedUser.DisplayName)
                ? matchedUser.Email
                : matchedUser.DisplayName,
            Roles = resolvedRoles,
            Claims = claims,
            MicrosoftObjectId = externalPrincipal.FindFirstValue("oid")
                ?? externalPrincipal.FindFirstValue("http://schemas.microsoft.com/identity/claims/objectidentifier"),
            MicrosoftTenantId = externalPrincipal.FindFirstValue("tid")
        };

        _logger.LogInformation(
            "Microsoft sign-in succeeded for {Email}. Roles: {Roles}. Permissions: {Permissions}",
            result.Email,
            string.Join(",", result.Roles),
            string.Join(",", result.Claims));

        return Task.FromResult(result);
    }

    /// <inheritdoc />
    public Task<bool> IsActiveAsync(ClaimsPrincipal principal, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var userId = principal.FindFirstValue(ApplicationClaimTypes.UserId);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Task.FromResult(false);
        }

        var catalog = _authorizationCatalog.CurrentValue;
        var isActive = catalog.Users.Any(user => string.Equals(user.Id, userId, StringComparison.OrdinalIgnoreCase) && user.IsActive);
        return Task.FromResult(isActive);
    }

    private static string? GetEmail(ClaimsPrincipal principal)
    {
        return principal.FindFirstValue(ClaimTypes.Email)
            ?? principal.FindFirstValue("preferred_username")
            ?? principal.FindFirstValue("email");
    }

    private static string Normalize(string email)
    {
        return email.Trim().ToUpperInvariant();
    }
}