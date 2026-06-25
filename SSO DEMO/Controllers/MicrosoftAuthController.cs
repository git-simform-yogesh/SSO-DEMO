using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SSO_DEMO.Options;

namespace SSO_DEMO.Controllers;

/// <summary>
/// Handles Microsoft sign-in, sign-out, and access-denied flows.
/// </summary>
[Route("auth/microsoft")]
public sealed class MicrosoftAuthController : Controller
{
    private readonly AppLinksOptions _appLinksOptions;
    private readonly ILogger<MicrosoftAuthController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MicrosoftAuthController"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="appLinksOptions">The application link and redirect options.</param>
    public MicrosoftAuthController(ILogger<MicrosoftAuthController> logger, IOptions<AppLinksOptions> appLinksOptions)
    {
        _logger = logger;
        _appLinksOptions = appLinksOptions.Value;
    }

    /// <summary>
    /// Starts the Microsoft OpenID Connect sign-in flow.
    /// </summary>
    /// <param name="returnUrl">The local URL to return to after a successful sign-in.</param>
    /// <returns>An authentication challenge result.</returns>
    [AllowAnonymous]
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl = null)
    {
        var safeReturnUrl = ResolveLocalRedirectUrl(returnUrl, _appLinksOptions.SignInRedirectUrl, "/Home/Index");
        var properties = new AuthenticationProperties
        {
            RedirectUri = safeReturnUrl
        };

        return Challenge(properties, OpenIdConnectDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// Signs the user out of the local cookie and Microsoft session.
    /// </summary>
    /// <returns>A sign-out result.</returns>
    [Authorize]
    [ValidateAntiForgeryToken]
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        _logger.LogInformation("Signing out user {UserName}.", User.Identity?.Name ?? "unknown");

        var properties = new AuthenticationProperties
        {
            RedirectUri = ResolveLocalRedirectUrl(null, _appLinksOptions.SignOutRedirectUrl, "/Home/Privacy")
        };

        return SignOut(
            properties,
            CookieAuthenticationDefaults.AuthenticationScheme,
            OpenIdConnectDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// Shows a user-friendly message when Microsoft authentication succeeds but internal authorization fails.
    /// </summary>
    /// <returns>The access denied view.</returns>
    [AllowAnonymous]
    [HttpGet("access-denied")]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private string ResolveLocalRedirectUrl(string? requestedUrl, string? configuredUrl, string fallbackUrl)
    {
        if (!string.IsNullOrWhiteSpace(requestedUrl) && Url.IsLocalUrl(requestedUrl))
        {
            return requestedUrl;
        }

        if (!string.IsNullOrWhiteSpace(configuredUrl) && Url.IsLocalUrl(configuredUrl))
        {
            return configuredUrl;
        }

        return fallbackUrl;
    }
}