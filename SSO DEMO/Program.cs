using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using SSO_DEMO.Middleware;
using SSO_DEMO.Options;
using SSO_DEMO.Security;
using SSO_DEMO.Services;

var builder = WebApplication.CreateBuilder(args);

var authorizationCatalog = builder.Configuration
    .GetSection(AuthorizationCatalogOptions.SectionName)
    .Get<AuthorizationCatalogOptions>() ?? new AuthorizationCatalogOptions();

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddOptions<AzureAdOptions>()
    .BindConfiguration(AzureAdOptions.SectionName);
builder.Services.AddOptions<AppLinksOptions>()
    .BindConfiguration(AppLinksOptions.SectionName);
builder.Services.AddOptions<AuthorizationCatalogOptions>()
    .BindConfiguration(AuthorizationCatalogOptions.SectionName);
builder.Services.AddScoped<IExternalAuthService, ExternalAuthService>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/auth/microsoft/login";
        options.AccessDeniedPath = "/auth/microsoft/access-denied";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    })
    .AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        var azureAd = builder.Configuration.GetSection(AzureAdOptions.SectionName);
        var instance = azureAd["Instance"]?.TrimEnd('/') ?? "https://login.microsoftonline.com";
        var tenantId = azureAd["TenantId"] ?? "common";

        options.Authority = $"{instance}/{tenantId}/v2.0";
        options.ClientId = azureAd["ClientId"] ?? string.Empty;
        options.ClientSecret = azureAd["ClientSecret"] ?? string.Empty;
        options.CallbackPath = azureAd["CallbackPath"] ?? "/signin-oidc";
        options.SignedOutCallbackPath = azureAd["SignedOutCallbackPath"] ?? "/signout-callback-oidc";
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.SaveTokens = true;
        options.GetClaimsFromUserInfoEndpoint = true;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");
        options.TokenValidationParameters.NameClaimType = "name";
        options.Events = OpenIdConnectEventFactory.Create();
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(ApplicationPolicies.CanViewOwnProfile, policy =>
        policy.RequireClaim(ApplicationClaimTypes.Permission, ApplicationPolicies.CanViewOwnProfile));

    options.AddPolicy(ApplicationPolicies.CanManageRoles, policy =>
        policy.RequireClaim(ApplicationClaimTypes.Permission, ApplicationPolicies.CanManageRoles));

    foreach (var permission in authorizationCatalog.Roles
                 .SelectMany(role => role.Claims)
                 .Where(static claim => !string.IsNullOrWhiteSpace(claim))
                 .Distinct(StringComparer.OrdinalIgnoreCase))
    {
        options.AddPolicy(permission, policy =>
            policy.RequireClaim(ApplicationClaimTypes.Permission, permission));
    }
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseMiddleware<ActiveUserMiddleware>();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

internal static class OpenIdConnectEventFactory
{
    public static OpenIdConnectEvents Create()
    {
        return new OpenIdConnectEvents
        {
            OnTokenValidated = async context =>
            {
                var authService = context.HttpContext.RequestServices.GetRequiredService<IExternalAuthService>();
                var result = await authService.AuthenticateWithMicrosoftAsync(
                    context.Principal ?? new System.Security.Claims.ClaimsPrincipal(),
                    context.HttpContext.RequestAborted);

                if (!result.Succeeded)
                {
                    context.HandleResponse();
                    context.Response.Redirect("/auth/microsoft/access-denied");
                    return;
                }

                var identity = new System.Security.Claims.ClaimsIdentity("Application");
                identity.AddClaim(new System.Security.Claims.Claim(ApplicationClaimTypes.UserId, result.UserId));
                identity.AddClaim(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, result.DisplayName));
                identity.AddClaim(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Email, result.Email));
                identity.AddClaim(new System.Security.Claims.Claim(ApplicationClaimTypes.AuthProvider, "Microsoft"));

                if (!string.IsNullOrWhiteSpace(result.MicrosoftObjectId))
                {
                    identity.AddClaim(new System.Security.Claims.Claim(ApplicationClaimTypes.ExternalObjectId, result.MicrosoftObjectId));
                }

                if (!string.IsNullOrWhiteSpace(result.MicrosoftTenantId))
                {
                    identity.AddClaim(new System.Security.Claims.Claim(ApplicationClaimTypes.ExternalTenantId, result.MicrosoftTenantId));
                }

                foreach (var role in result.Roles)
                {
                    identity.AddClaim(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, role));
                }

                foreach (var permission in result.Claims)
                {
                    identity.AddClaim(new System.Security.Claims.Claim(ApplicationClaimTypes.Permission, permission));
                }

                context.Principal!.AddIdentity(identity);
            },
            OnRemoteFailure = context =>
            {
                context.HandleResponse();
                context.Response.Redirect("/auth/microsoft/access-denied");
                return Task.CompletedTask;
            }
        };
    }
}
