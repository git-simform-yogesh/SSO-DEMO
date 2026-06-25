using System.Security.Claims;

namespace SSO_DEMO.Services;

/// <summary>
/// Resolves Microsoft-authenticated users into internal application authorization data.
/// </summary>
public interface IExternalAuthService
{
    /// <summary>
    /// Authenticates a Microsoft principal against the internal user catalog.
    /// </summary>
    /// <param name="externalPrincipal">The Microsoft-authenticated principal.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The internal authorization result.</returns>
    Task<ExternalAuthenticationResult> AuthenticateWithMicrosoftAsync(ClaimsPrincipal externalPrincipal, CancellationToken ct);

    /// <summary>
    /// Determines whether the currently authenticated user remains active.
    /// </summary>
    /// <param name="principal">The current application principal.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns><c>true</c> when the user remains active; otherwise <c>false</c>.</returns>
    Task<bool> IsActiveAsync(ClaimsPrincipal principal, CancellationToken ct);
}