namespace SSO_DEMO.ViewModels;

/// <summary>
/// Represents the landing page state for the Microsoft SSO demo.
/// </summary>
public sealed class HomeIndexViewModel
{
    /// <summary>
    /// Gets or sets the current display name.
    /// </summary>
    public string? DisplayName { get; set; }

    /// <summary>
    /// Gets or sets the current email.
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Gets or sets the SLA application URL.
    /// </summary>
    public string SlaAppUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Microsoft Teams URL.
    /// </summary>
    public string TeamsUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the SharePoint URL.
    /// </summary>
    public string SharePointUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Outlook URL.
    /// </summary>
    public string OutlookUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the resolved internal roles.
    /// </summary>
    public IReadOnlyCollection<string> Roles { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Gets or sets the resolved internal permissions.
    /// </summary>
    public IReadOnlyCollection<string> Permissions { get; set; } = Array.Empty<string>();
}