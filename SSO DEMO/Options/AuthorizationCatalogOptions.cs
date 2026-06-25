namespace SSO_DEMO.Options;

/// <summary>
/// Represents the internal authorization catalog used after Microsoft authentication succeeds.
/// </summary>
public sealed class AuthorizationCatalogOptions
{
    /// <summary>
    /// Gets the configuration section name.
    /// </summary>
    public const string SectionName = "Authorization";

    /// <summary>
    /// Gets or sets the default role applied when a mapped user has no explicit roles.
    /// </summary>
    public string DefaultRole { get; set; } = "DefaultUser";

    /// <summary>
    /// Gets or sets the internal roles.
    /// </summary>
    public IList<AuthorizationRoleOptions> Roles { get; set; } = new System.Collections.Generic.List<AuthorizationRoleOptions>();

    /// <summary>
    /// Gets or sets the internal users.
    /// </summary>
    public IList<AuthorizationUserOptions> Users { get; set; } = new System.Collections.Generic.List<AuthorizationUserOptions>();
}

/// <summary>
/// Represents an internal role and its permissions.
/// </summary>
public sealed class AuthorizationRoleOptions
{
    /// <summary>
    /// Gets or sets the role name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the claims assigned to the role.
    /// </summary>
    public IList<string> Claims { get; set; } = new System.Collections.Generic.List<string>();
}

/// <summary>
/// Represents an internal user that can be matched to a Microsoft identity.
/// </summary>
public sealed class AuthorizationUserOptions
{
    /// <summary>
    /// Gets or sets the internal user identifier.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the email address used to match Microsoft identities.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the display name shown in the application.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the user is active.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Gets or sets the admin-managed internal roles.
    /// </summary>
    public IList<string> Roles { get; set; } = new System.Collections.Generic.List<string>();
}