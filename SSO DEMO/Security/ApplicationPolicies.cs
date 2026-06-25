namespace SSO_DEMO.Security;

/// <summary>
/// Defines the sample policies enforced by the MVC application.
/// </summary>
public static class ApplicationPolicies
{
    /// <summary>
    /// The profile-view policy.
    /// </summary>
    public const string CanViewOwnProfile = "CanViewOwnProfile";

    /// <summary>
    /// The role-management policy.
    /// </summary>
    public const string CanManageRoles = "CanManageRoles";
}