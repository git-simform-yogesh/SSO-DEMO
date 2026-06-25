using Microsoft.AspNetCore.Authentication;

namespace SSO_DEMO.Middleware;

/// <summary>
/// Ensures authenticated users remain active in the internal authorization catalog.
/// </summary>
public sealed class ActiveUserMiddleware
{
    private readonly RequestDelegate _next;

    /// <summary>
    /// Initializes a new instance of the <see cref="ActiveUserMiddleware"/> class.
    /// </summary>
    /// <param name="next">The next middleware delegate.</param>
    public ActiveUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>
    /// Executes the middleware for the current request.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    /// <param name="externalAuthService">The external authentication service.</param>
    /// <returns>A task that completes when processing finishes.</returns>
    public async Task InvokeAsync(HttpContext context, Services.IExternalAuthService externalAuthService)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var isActive = await externalAuthService.IsActiveAsync(context.User, context.RequestAborted);
            if (!isActive)
            {
                await context.SignOutAsync();
                context.Response.Redirect("/auth/microsoft/access-denied");
                return;
            }
        }

        await _next(context);
    }
}