namespace SSO_DEMO.Services;

/// <summary>
/// Represents the result of resolving an external Microsoft identity into an internal authorization context.
/// </summary>
public sealed class ExternalAuthenticationResult
{
    /// <summary>
    /// Gets a failed authentication result.
    /// </summary>
    /// <param name="reason">The user-facing failure reason.</param>
    /// <returns>A failed result.</returns>
    public static ExternalAuthenticationResult Failed(string reason)
    {
        return new ExternalAuthenticationResult
        {
            Succeeded = false,
            FailureReason = reason
        };
    }

    /// <summary>
    /// Gets a value indicating whether authentication succeeded.
    /// </summary>
    public bool Succeeded { get; init; }

    /// <summary>
    /// Gets or sets the internal user identifier.
    /// </summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the matched email address.
    /// </summary>
    public string Email { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the display name.
    /// </summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the resolved internal roles.
    /// </summary>
    public IReadOnlyCollection<string> Roles { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Gets or sets the resolved internal permissions.
    /// </summary>
    public IReadOnlyCollection<string> Claims { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Gets or sets the Microsoft object identifier.
    /// </summary>
    public string? MicrosoftObjectId { get; init; }

    /// <summary>
    /// Gets or sets the Microsoft tenant identifier.
    /// </summary>
    public string? MicrosoftTenantId { get; init; }

    /// <summary>
    /// Gets or sets the failure reason when authentication does not succeed.
    /// </summary>
    public string? FailureReason { get; init; }
}