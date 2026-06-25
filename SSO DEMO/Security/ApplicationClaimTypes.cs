namespace SSO_DEMO.Security;

/// <summary>
/// Defines application claim types added after Microsoft authentication succeeds.
/// </summary>
public static class ApplicationClaimTypes
{
    /// <summary>
    /// The internal user identifier claim type.
    /// </summary>
    public const string UserId = "app_user_id";

    /// <summary>
    /// The internal permission claim type.
    /// </summary>
    public const string Permission = "app_permission";

    /// <summary>
    /// The external object identifier claim type.
    /// </summary>
    public const string ExternalObjectId = "microsoft_object_id";

    /// <summary>
    /// The external tenant identifier claim type.
    /// </summary>
    public const string ExternalTenantId = "microsoft_tenant_id";

    /// <summary>
    /// The authentication provider claim type.
    /// </summary>
    public const string AuthProvider = "auth_provider";
}