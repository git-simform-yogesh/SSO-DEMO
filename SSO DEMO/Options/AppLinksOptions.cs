namespace SSO_DEMO.Options;

/// <summary>
/// Represents application links and redirect targets used by the UI and auth flow.
/// </summary>
public sealed class AppLinksOptions
{
    /// <summary>
    /// Gets the configuration section name.
    /// </summary>
    public const string SectionName = "AppLinks";

    /// <summary>
    /// Gets or sets the SLA application URL.
    /// </summary>
    public string SlaAppUrl { get; set; } = "https://localhost:44371";

    /// <summary>
    /// Gets or sets the Microsoft Teams URL.
    /// </summary>
    public string TeamsUrl { get; set; } = "https://teams.microsoft.com/";

    /// <summary>
    /// Gets or sets the SharePoint launch URL.
    /// </summary>
    public string SharePointUrl { get; set; } = "https://www.office.com/launch/sharepoint";

    /// <summary>
    /// Gets or sets the Outlook web URL.
    /// </summary>
    public string OutlookUrl { get; set; } = "https://outlook.office.com/mail/";

    /// <summary>
    /// Gets or sets the local URL used after a successful sign-in.
    /// </summary>
    public string SignInRedirectUrl { get; set; } = "/Home/Index";

    /// <summary>
    /// Gets or sets the local URL used after sign-out completes.
    /// </summary>
    public string SignOutRedirectUrl { get; set; } = "/Home/Privacy";
}