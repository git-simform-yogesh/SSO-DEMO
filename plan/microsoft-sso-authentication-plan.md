# Microsoft SSO Authentication Implementation Plan

## 1. Architecture Overview

### 1.1 Current State Analysis
The application currently uses:
- **Authentication**: ASP.NET Core Identity with email/password credentials via `UserManager<Users>`
- **Authorization**: Claims-based authorization with admin-managed roles and permissions
- **Token Strategy**: JWT Bearer tokens for API endpoints, Cookie authentication for MVC views
- **User Model**: Custom `Users` entity extending `IdentityUser<int>` with additional business properties
- **Permission Model**: ClaimsMaster-driven policies, RoleClaim mappings, UserRole assignments
- **Session Management**: Cookie-based sessions with refresh token support

### 1.2 Target State Architecture
The new implementation will introduce Microsoft SSO 
- **Authentication**: Microsoft Entra ID (Azure AD) OAuth 2.0 / OpenID Connect
- **Authorization**: **No change** — existing role and claims infrastructure remains authoritative
- **Token Strategy**: JWT tokens issued by Microsoft for authentication, internal JWT with claims for authorization
- **User Mapping**: Microsoft identity (email/UPN) mapped to existing `Users` table records
- **Default Access**: Predefined minimal role for users with no explicit role assignment
- **Admin Control**: Role and permission management remains exclusively admin-controlled

### 1.3 Integration Approach
**Hybrid Authentication Architecture**:
1. Microsoft SSO authenticates the user's identity (who they are)
2. Internal authorization service resolves user's internal role and claims (what they can do)
3. JWT token is enriched with internal claims before being issued to the client
4. No SSO claims are used for authorization decisions beyond identity mapping

## 2. Authentication Flow Design

### 2.1 Standard Login Flow (AC1, AC2, AC4)

```
┌─────────┐                ┌──────────────┐              ┌─────────────┐              ┌──────────────┐
│ Client  │                │ Application  │              │ Microsoft   │              │ Internal DB  │
│         │                │ (OIDC)       │              │ Entra ID    │              │ (Users/Roles)│
└────┬────┘                └──────┬───────┘              └──────┬──────┘              └──────┬───────┘
     │                            │                             │                            │
     │ 1. Click "Sign In"         │                             │                            │
     ├───────────────────────────>│                             │                            │
     │                            │                             │                            │
     │                            │ 2. Redirect to Microsoft    │                            │
     │                            │    SSO login                │                            │
     │<───────────────────────────┼─────────────────────────────>                            │
     │                            │                             │                            │
     │ 3. User authenticates      │                             │                            │
     │    with Microsoft          │                             │                            │
     ├────────────────────────────┼─────────────────────────────>                            │
     │                            │                             │                            │
     │                            │ 4. Authorization code       │                            │
     │<───────────────────────────┼─────────────────────────────┤                            │
     │                            │                             │                            │
     │ 5. Callback with auth code │                             │                            │
     ├───────────────────────────>│                             │                            │
     │                            │                             │                            │
     │                            │ 6. Exchange code for tokens │                            │
     │                            ├─────────────────────────────>                            │
     │                            │                             │                            │
     │                            │ 7. ID Token + Access Token  │                            │
     │                            │<─────────────────────────────┤                            │
     │                            │                             │                            │
     │                            │ 8. Query internal user by email/UPN                      │
     │                            ├──────────────────────────────┼───────────────────────────>│
     │                            │                             │                            │
     │                            │ 9. Return user + roles + claims                          │
     │                            │<─────────────────────────────┼────────────────────────────┤
     │                            │                             │                            │
     │                            │ 10. Generate internal JWT   │                            │
     │                            │     with user claims        │                            │
     │                            │                             │                            │
     │ 11. Application JWT token  │                             │                            │
     │    (with internal claims)  │                             │                            │
     │<───────────────────────────┤                             │                            │
     │                            │                             │                            │
```

### 2.2 First-Time User Flow (AC8, AC9)

```
1. Microsoft SSO succeeds
2. Query `Users` table by normalized email/UPN
3. IF user record exists:
     IF user has role assignment (UserRoles table):
          Load role and associated claims → Grant access
     ELSE:
          Apply minimal default role → Grant access (AC5, AC8)
   ELSE:
       Deny access with message (AC7, AC9)
```

### 2.3 Authorization Check Flow (AC10, AC11)

```
1. Request arrives with JWT token
2. Validate token signature and claims
3. Extract UserId from token
4. Load current user roles and claims from database (fresh read on each request or cached short-term)
5. Evaluate policy requirement against user claims
6. Allow or deny action
```

### 2.4 Logout Flow (AC12)

```
1. Client initiates logout
2. Invalidate application session/cookie
3. Clear refresh token from Users table
4. Optionally: redirect to Microsoft SSO logout endpoint to end SSO session
5. Redirect to public landing page
```

## 3. Code-Level Breakdown

### 3.1 NuGet Package Dependencies
**Task T01: Add Microsoft Authentication Packages**
- `Microsoft.AspNetCore.Authentication.OpenIdConnect` (>= 8.0.0)
- `Microsoft.Identity.Web` (>= 2.x)
- `Microsoft.Identity.Web.UI` (>= 2.x)

### 3.2 Configuration Updates
**Task T02: Update appsettings.json**
```json
"AzureAd": {
  "Instance": "https://login.microsoftonline.com/",
  "TenantId": "{tenant-id}",
  "ClientId": "{client-id}",
  "ClientSecret": "{client-secret}",
  "CallbackPath": "/signin-oidc",
  "SignedOutCallbackPath": "/signout-callback-oidc"
},
"Authentication": {
  "DefaultRole": "DefaultUser",
  "MinimalAccessClaims": ["CanViewOwnProfile"]
}
```
- Store ClientSecret in environment variables or AWS Secrets Manager (do not commit to source control)
- Configure separate values for Development, Staging, Production

**Task T03: Register Azure AD Application**
- Create app registration in Azure Portal
- Configure redirect URIs: `https://{app-domain}/signin-oidc`
- Configure logout URIs: `https://{app-domain}/signout-callback-oidc`
- Grant API permissions: `User.Read`, `openid`, `profile`, `email`
- Generate client secret and store securely

### 3.3 Database Schema Changes
**Task T04: Add External Identity Mapping**
Create migration to add Microsoft identity tracking to Users table:
```sql
ALTER TABLE Users
ADD MicrosoftObjectId NVARCHAR(100) NULL,
    MicrosoftTenantId NVARCHAR(100) NULL,
    ExternalAuthProvider NVARCHAR(50) NULL,
    LastExternalAuthDate DATETIME2 NULL;

CREATE NONCLUSTERED INDEX IX_Users_MicrosoftObjectId 
ON Users(MicrosoftObjectId) WHERE MicrosoftObjectId IS NOT NULL;
```
- `MicrosoftObjectId`: Unique identifier from Microsoft (`oid` claim)
- `MicrosoftTenantId`: Azure tenant ID
- `ExternalAuthProvider`: "Microsoft" or null for legacy users
- `LastExternalAuthDate`: Audit timestamp for last SSO login

**Task T05: Create Default Role and Claims**
- Create new role in `AspNetRoles`: "DefaultUser" or equivalent
- Assign minimal claims to this role in `ApplicationRoleClaim`:
  - Example: `CanViewOwnProfile`, `CanViewPublicContent`
- Configure in appsettings under `Authentication:DefaultRole`

### 3.4 Service Layer Implementation

**Task T06: Create IExternalAuthService Interface**
Define contract in `SoberLivingAmerica.Services/IServices/`:
```csharp
public interface IExternalAuthService
{
    Task<AuthenticationResult> AuthenticateWithMicrosoftAsync(
        ClaimsPrincipal externalPrincipal, 
        CancellationToken ct);
    
    Task<Users?> FindOrMapUserAsync(
        string email, 
        string microsoftObjectId, 
        CancellationToken ct);
    
    Task<IList<string>> GetUserClaimsAsync(
        int userId, 
        CancellationToken ct);
}
```

**Task T07: Implement ExternalAuthService**
Create in `SoberLivingAmerica.Services/Services/`:
- Extract email and OID from Microsoft principal
- Query `Users` table by email (case-insensitive)
- If user found:
  - Update `MicrosoftObjectId`, `LastExternalAuthDate`
  - Query `AspNetUserRoles` for role assignments
  - If no role found: assign default role (AC5)
  - Load role claims via `ApplicationRoleClaim`
  - Return success with claims
- If user not found:
  - Return failure with access-denied result (AC7, AC9)
- Do NOT auto-create users or roles

**Task T08: Update IJwtFactory Interface**
Add method for SSO token generation:
```csharp
Task<string> GenerateEncodedTokenForExternalAuthAsync(
    int userId, 
    string userName, 
    IList<string> claims,
    CancellationToken ct);
```

**Task T09: Implement JWT Generation for SSO Users**
- Generate standard JWT with issuer, audience, expiration
- Include internal user claims (not Microsoft claims)
- Include `UserId`, `UserName`, `Email` claims
- Include all role claims from database
- Sign with application's secret key (existing `AuthSettings.SecretKey`)

### 3.5 Controller Changes

**Task T10: Create MicrosoftAuthController**
New controller in `SoberLivingAmerica.Web/Controllers/`:
```csharp
[ApiController]
[Route("api/auth/microsoft")]
public class MicrosoftAuthController : ControllerBase
{
    [HttpGet("login")]
    [AllowAnonymous]
    public IActionResult Login(string returnUrl = "/")
    {
        // Trigger OIDC challenge to Microsoft
    }
    
    [HttpGet("callback")]
    [AllowAnonymous]
    public async Task<IActionResult> Callback()
    {
        // Handle OIDC callback
        // Map external identity to internal user
        // Generate internal JWT
        // Return token or redirect
    }
    
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        // Clear application session
        // Clear refresh token
        // Sign out from OIDC
    }
}
```

**Task T11: Update Existing AuthApiController**
- Mark `/api/auth/login` as `[Obsolete]` or maintain for transition period
- Document that Microsoft SSO is the new standard
- Optionally: add feature flag to support both methods during migration

### 3.6 Startup and Middleware Configuration

**Task T12: Update Startup.ConfigureServices**
Add Microsoft Identity Web integration:
```csharp
services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
})
.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    // Existing cookie configuration
})
.AddMicrosoftIdentityWebApp(Configuration.GetSection("AzureAd"))
.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
{
    // Existing JWT configuration for internal tokens
});
```

**Task T13: Configure OpenIdConnect Events**
Handle token validation and user mapping:
```csharp
.AddMicrosoftIdentityWebApp(Configuration.GetSection("AzureAd"), options =>
{
    options.Events.OnTokenValidated = async ctx =>
    {
        var authService = ctx.HttpContext.RequestServices
            .GetRequiredService<IExternalAuthService>();
        
        var result = await authService.AuthenticateWithMicrosoftAsync(
            ctx.Principal, 
            ctx.HttpContext.RequestAborted);
        
        if (!result.Success)
        {
            ctx.Fail("Access denied. No authorized user account found.");
        }
    };
    
    options.Events.OnRemoteFailure = ctx =>
    {
        ctx.Response.Redirect("/access-denied");
        ctx.HandleResponse();
        return Task.CompletedTask;
    };
});
```

**Task T14: Update Authorization Policies**
No changes required — existing policy infrastructure remains:
```csharp
services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    
    foreach (var claim in context.ClaimsMaster.ToList())
        options.AddPolicy(claim.ClaimType, policy => policy.RequireClaim(claim.ClaimType));
});
```

### 3.7 UI/UX Changes

**Task T15: Update Login View**
Modify `Views/Account/Login.cshtml` or equivalent:
- Replace username/password form with "Sign in with Microsoft" button
- Button triggers GET request to `/api/auth/microsoft/login`
- Remove legacy login form or hide behind feature flag
- Add clear messaging: "Sign in using your Microsoft account"

**Task T16: Create Access Denied View**
Create `Views/Account/AccessDenied.cshtml`:
- Display user-friendly message (AC7)
- "Your account is not authorized to access this application. Please contact your administrator."
- Provide support contact information
- Do NOT expose technical details or internal user structure

**Task T17: Update Navigation/User Menu**
- Display authenticated user's name from Microsoft profile
- Update logout link to call `/api/auth/microsoft/logout`
- Show user email or display name from internal `Users` record

## 4. User Mapping & Authorization

### 4.1 Identity Resolution Strategy
**Primary Key**: Email address (normalized, case-insensitive)
- Microsoft `email` or `preferred_username` claim → match to `Users.NormalizedEmail`
- Secondary: Store Microsoft `oid` (Object ID) in `Users.MicrosoftObjectId` for future lookups
- Do NOT use Microsoft display name or other claims to modify internal user data

### 4.2 Role Assignment Logic (AC4, AC5, AC10)
```plaintext
AuthenticateUser(microsoftPrincipal):
  1. Extract email from Microsoft claims
  2. Query Users table WHERE NormalizedEmail = UPPER(email)
  3. IF Users record NOT found:
       RETURN AccessDenied (AC7, AC9)
  4. Update MicrosoftObjectId, LastExternalAuthDate
  5. Query AspNetUserRoles WHERE UserId = user.Id
  6. IF role assignments exist:
       Load all role claims from ApplicationRoleClaim
       RETURN Success with claims (AC2, AC4)
  7. ELSE (no explicit role):
       Load default role from configuration
       Load default role claims
       RETURN Success with minimal claims (AC5, AC8)
```

### 4.3 Default Access Level (AC5, AC6)
**Configuration**:
- Define default role: `DefaultUser`
- Define minimal claims: `CanViewOwnProfile`, `CanViewPublicContent` (example)
- Document clearly which actions are allowed under default access

**Enforcement**:
- All restricted endpoints MUST have `[Authorize(Policy = "SpecificClaim")]` attribute
- Users with default role can ONLY access endpoints without specific claim requirements or where claim matches default claims
- Attempting restricted actions returns 403 Forbidden (AC6)

### 4.4 Admin Role Management (AC10)
**No automation** — all role changes are manual:
- Admins use existing user management interface to assign/update roles
- Role changes update `AspNetUserRoles` table
- Claim changes update `ApplicationRoleClaim` table
- Changes take effect on next login or when user's token is refreshed
- Consider real-time cache invalidation if using distributed cache for claims

## 5. Acceptance Criteria Mapping

| AC ID | Acceptance Criterion | Implementation Tasks | Validation Approach |
|-------|---------------------|---------------------|---------------------|
| AC1 | User selects sign-in → Microsoft SSO starts, no custom username/password prompt | T15 (Update Login View), T10 (MicrosoftAuthController.Login) | Manual: Click "Sign In" and verify redirect to Microsoft login. Verify no password field exists. |
| AC2 | Microsoft SSO success + internal user match → grant access per internal role | T07 (ExternalAuthService), T10 (Callback), T13 (OnTokenValidated) | Integration test: Mock Microsoft auth, verify internal role/claims loaded. |
| AC3 | User signed in → token-based auth established, token not used for role assignment | T09 (JWT generation), T13 (OnTokenValidated), T07 (claims from DB only) | Unit test: Verify generated JWT contains only internal claims. Verify no Microsoft claims are used in authorization. |
| AC4 | Existing admin-assigned role → controls authorization after login | T07 (Load role from AspNetUserRoles), T14 (Authorization policies unchanged) | Integration test: User with "Manager" role -> verify Manager claims present in token. |
| AC5 | Valid user, no role → sign in with minimal default access | T05 (Create default role), T07 (Apply default when no role found) | Integration test: User with no UserRoles entry -> verify default role claims applied. |
| AC6 | User with default access attempts restricted action → deny | T14 (Existing policy enforcement), controller `[Authorize(Policy)]` attributes | Integration test: User with default role calls restricted endpoint -> 403 Forbidden. |
| AC7 | Microsoft SSO success, no internal user → deny + clear message | T07 (Return failure), T16 (Access Denied view), T13 (OnTokenValidated failure) | Integration test: New Microsoft identity not in Users table -> access denied message shown. |
| AC8 | First-time SSO, internal user exists prepared by admin → grant access per internal role or default | T07 (User mapping logic, apply role or default) | Integration test: Pre-created user record + first SSO login -> access granted with correct role. |
| AC9 | First-time SSO, no internal mapping → deny, no auto-creation | T07 (No user creation logic) | Integration test: SSO user not in Users table -> access denied. Verify no new Users record created. |
| AC10 | Admin updates user role → updated role applied on next login | T07 (Fresh DB query for roles), verify no claim caching or short-lived cache | Manual: Admin changes role in UI, user logs out/in -> verify new claims in token. |
| AC11 | Authenticated user attempts action → allow/deny based on internal role or default claims | T14 (Authorization policies), T07 (Claims loaded from DB) | Integration test: Multiple scenarios with different roles/permissions -> verify correct authorization. |
| AC12 | User logs out → session ends, protected resources inaccessible | T10 (Logout endpoint), clear cookie and refresh token | Manual: Logout -> attempt to access protected page -> redirected to login. |

## 6. Security Considerations

### 6.1 Token Security
- **Microsoft ID Token**: Short-lived, validated by Microsoft Identity Web middleware
- **Internal JWT**: Signed with application secret, contains internal claims only
- **Refresh Token**: Stored in Users table, cleared on logout, rotated on refresh
- **Secret Storage**: Store `ClientSecret` and signing keys in AWS Secrets Manager or Azure Key Vault

### 6.2 HTTPS Requirements
- All authentication flows MUST use HTTPS in production
- Configure HSTS headers
- Validate SSL certificates in all environments

### 6.3 CSRF Protection
- Enable anti-forgery tokens for state-changing operations
- OIDC middleware includes built-in state parameter protection
- Maintain existing CSRF protection for API endpoints

### 6.4 Authorization Bypass Prevention
- Never extract role/permission from Microsoft SSO token for authorization
- Always query internal database for current role assignments
- Validate user account is active (`Users.Active = true`)
- Implement audit logging for all authentication events

### 6.5 Session Management
- Set appropriate cookie expiration (align with JWT expiration)
- Implement sliding expiration for active users
- Force re-authentication for sensitive operations
- Clear refresh tokens on logout

### 6.6 Audit Logging
**Task T18: Add Authentication Audit Logging**
Create `AuthenticationAuditLog` table:
```sql
CREATE TABLE AuthenticationAuditLog (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NULL,
    Email NVARCHAR(256) NOT NULL,
    AuthProvider NVARCHAR(50) NOT NULL,
    EventType NVARCHAR(50) NOT NULL, -- Login, LoginFailed, Logout, AccessDenied
    Success BIT NOT NULL,
    FailureReason NVARCHAR(500) NULL,
    IpAddress NVARCHAR(45) NULL,
    UserAgent NVARCHAR(500) NULL,
    EventTimestamp DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);
```
Log all authentication attempts, successes, and failures.

## 7. Edge Cases & Failure Handling

### 7.1 Microsoft SSO Unavailable
**Scenario**: Microsoft Entra ID service outage
**Handling**:
- Display user-friendly error: "Authentication service temporarily unavailable"
- Log error with correlation ID for support
- Provide retry mechanism
- Consider fallback to legacy auth during transition (feature flag)

### 7.2 User Deactivated Mid-Session
**Scenario**: Admin deactivates user while user is logged in
**Handling**:
- Check `Users.Active` flag in authorization pipeline (custom middleware)
- If inactive, return 401 Unauthorized and clear session
- Force user to re-authenticate (which will fail)

**Task T19: Add Active User Middleware**
```csharp
public class ActiveUserMiddleware
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var userId = GetUserIdFromClaims(context.User);
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null || !user.Active)
            {
                await context.SignOutAsync();
                context.Response.Redirect("/access-denied");
                return;
            }
        }
        await _next(context);
    }
}
```

### 7.3 Role Changed Mid-Session
**Scenario**: Admin changes user's role while user is logged in
**Handling**:
- Current session continues with old claims until token expires
- Option 1: Short token lifetime (15-30 minutes) — claims refresh naturally
- Option 2: Implement SignalR or polling mechanism to detect role changes and force re-authentication
- Document expected delay for role changes to take effect

### 7.4 Email Address Changes
**Scenario**: User's email changes in Microsoft AD or internal system
**Handling**:
- Microsoft email change: User can no longer log in (email mismatch)
- Admin must update `Users.Email` and `NormalizedEmail` to match new Microsoft email
- Provide admin tool or stored procedure to update email and preserve user history

**Task T20: Create Admin Email Update Helper**
Create stored procedure or admin service method to update email safely:
- Update `Email`, `NormalizedEmail`
- Update `MicrosoftObjectId` if needed
- Preserve audit trail

### 7.5 Multiple Accounts with Same Email
**Scenario**: Multiple `Users` records with same email (data quality issue)
**Handling**:
- Enforce unique constraint on `NormalizedEmail` during migration
- Identify duplicates before rollout
- Provide data cleanup script to merge or disambiguate accounts
- Authentication will fail with log entry if duplicates exist post-cleanup

**Task T21: Pre-Migration Data Validation**
SQL query to identify duplicates:
```sql
SELECT NormalizedEmail, COUNT(*)
FROM Users
WHERE Active = 1
GROUP BY NormalizedEmail
HAVING COUNT(*) > 1;
```
Resolve all duplicates before enabling SSO.

### 7.6 User Has No Email
**Scenario**: Users record exists but email is NULL or empty
**Handling**:
- Require email for all active users during migration
- Block SSO for users without email
- Provide admin UI to add email before SSO is enabled for that user

### 7.7 Concurrent Login with Legacy and SSO
**Scenario**: During transition, user logs in via legacy auth, then via SSO
**Handling**:
- Legacy login: Generate JWT with legacy flag
- SSO login: Generate JWT with SSO flag
- Both sessions valid until token expiration
- Consider forcing single-session per user if required (store session ID in Users table)

## 8. API & Configuration Changes

### 8.1 New API Endpoints
| Endpoint | Method | Authentication | Description |
|----------|--------|---------------|-------------|
| `/api/auth/microsoft/login` | GET | Anonymous | Initiates OIDC challenge to Microsoft |
| `/api/auth/microsoft/callback` | GET | Anonymous (OIDC) | Handles OIDC callback, generates internal JWT |
| `/api/auth/microsoft/logout` | POST | Authenticated | Logs out user, clears session and refresh token |
| `/api/auth/status` | GET | Authenticated | Returns current user info and claims (for debugging) |

### 8.2 Configuration Keys
**New appsettings.json keys**:
```json
"AzureAd": {
  "Instance": "https://login.microsoftonline.com/",
  "TenantId": "",
  "ClientId": "",
  "ClientSecret": "",
  "CallbackPath": "/signin-oidc",
  "SignedOutCallbackPath": "/signout-callback-oidc"
},
"Authentication": {
  "DefaultRole": "DefaultUser",
  "TokenExpirationMinutes": 30,
  "RefreshTokenExpirationHours": 24,
  "EnableLegacyAuth": false
}
```

**Environment-specific configuration**:
- Development: Test tenant, localhost redirect URIs
- Staging: Staging tenant or production tenant with staging redirect URIs
- Production: Production tenant, production redirect URIs

### 8.3 Feature Flags
**Task T22: Implement Feature Flags**
Use configuration or feature management library (e.g., `Microsoft.FeatureManagement`):
- `EnableMicrosoftSSO`: Default false, enable during rollout
- `EnableLegacyAuth`: Default true during transition, disable after migration
- Control flags via appsettings or environment variables

## 9. Impact Analysis

### 9.1 Affected Components
| Component | Impact Level | Changes Required |
|-----------|-------------|------------------|
| `SoberLivingAmerica.Web` (Startup.cs) | High | Add OIDC authentication, configure middleware |
| `SoberLivingAmerica.Web` (AuthApiController) | Medium | Add obsolete warnings or maintain for legacy |
| `SoberLivingAmerica.Web` (Views/Login) | High | Replace login UI with Microsoft SSO button |
| `SoberLivingAmerica.Services` | High | New IExternalAuthService, ExternalAuthService |
| `SoberLivingAmerica.Database` (Users table) | Medium | Add Microsoft identity columns, index |
| `SoberLivingAmerica.Database` (ApplicationRoleClaim) | Low | Add default role and claims |
| Client applications (if any) | Medium | Update to use new login endpoint, handle new token format |

### 9.2 Backward Compatibility
**Transition Period**:
- Support both legacy auth and SSO during migration
- Use feature flags to control availability
- Gradually migrate users to SSO
- Deprecate legacy auth after full migration

**Token Backward Compatibility**:
- Internal JWT format should remain compatible
- Claims structure unchanged
- Existing API clients should work without modification

### 9.3 Rollback Plan
**If SSO implementation fails**:
1. Disable `EnableMicrosoftSSO` feature flag
2. Re-enable `EnableLegacyAuth` flag
3. Revert login UI to show username/password form
4. Legacy authentication paths remain functional
5. No data loss — Users table changes are additive

**Rollback checklist**:
- Verify legacy auth still functional in lower environments before production rollout
- Maintain database migration rollback scripts
- Document rollback procedure in runbook

### 9.4 Performance Considerations
**Additional latency**:
- Microsoft SSO redirect adds ~1-3 seconds to initial login
- Token validation: ~10-50ms per request (cached public keys)
- Database query for role/claims: ~20-100ms (optimize with caching)

**Optimization opportunities**:
- Cache user claims for 5-15 minutes (balance security vs. performance)
- Use distributed cache (Redis) for claim storage in multi-server environments
- Eager-load role claims in single query with `Include()`

**Task T23: Implement Claims Caching**
```csharp
public async Task<IList<string>> GetUserClaimsAsync(int userId, CancellationToken ct)
{
    var cacheKey = $"user-claims:{userId}";
    var cached = await _cache.GetStringAsync(cacheKey, ct);
    if (cached != null)
        return JsonSerializer.Deserialize<List<string>>(cached);
    
    var claims = await LoadClaimsFromDatabase(userId, ct);
    await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(claims), 
        new DistributedCacheEntryOptions 
        { 
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) 
        }, ct);
    
    return claims;
}
```

### 9.5 Testing Impact
**New test scenarios required**:
- Unit tests for ExternalAuthService, user mapping, default role assignment
- Integration tests for OIDC flow (use mock provider or test tenant)
- E2E tests for complete login flow, logout, access denied
- Security tests for authorization bypass attempts
- Load tests to measure SSO performance impact

**Minimum test coverage**:
- 80% coverage for ExternalAuthService
- Integration test for each AC (12 tests minimum)
- Smoke tests for all new API endpoints

## 10. Rollout Strategy

### 10.1 Pre-Deployment Checklist
**Infrastructure**:
- [ ] Azure AD app registration created for each environment
- [ ] Client secrets generated and stored in secrets manager
- [ ] Redirect URIs configured in Azure AD
- [ ] API permissions granted and admin-consented

**Database**:
- [ ] Migration scripts tested in lower environments
- [ ] Default role and claims created
- [ ] Data validation complete (no duplicate emails, all active users have email)
- [ ] Index on MicrosoftObjectId created

**Code**:
- [ ] All tasks T01-T23 completed
- [ ] Code reviewed and approved
- [ ] Unit and integration tests passing
- [ ] Security review completed

**Configuration**:
- [ ] appsettings updated for all environments
- [ ] Feature flags configured
- [ ] Secrets deployed to secrets manager

**Documentation**:
- [ ] User documentation updated (how to log in with Microsoft)
- [ ] Admin documentation updated (how to manage roles after SSO)
- [ ] Support team trained on new authentication flow
- [ ] Troubleshooting guide created

### 10.2 Phased Rollout Plan

#### Phase 1: Development Environment (Week 1)
1. Deploy infrastructure changes (Azure AD app)
2. Deploy code with `EnableMicrosoftSSO=false`, `EnableLegacyAuth=true`
3. Run database migrations
4. Enable `EnableMicrosoftSSO=true`, keep legacy auth enabled
5. Test with development team
6. Validate all ACs
7. Fix issues and iterate

#### Phase 2: Staging Environment (Week 2)
1. Deploy to staging with both auth methods enabled
2. Conduct UAT with select users
3. Test role management workflows
4. Test access denied scenarios
5. Test logout and session management
6. Performance testing
7. Security testing (penetration test recommended)
8. Validate rollback procedure

#### Phase 3: Production Soft Launch (Week 3)
1. Deploy to production with both auth methods enabled
2. Announce SSO availability to users
3. Encourage voluntary adoption
4. Monitor authentication logs and error rates
5. Gather user feedback
6. Maintain legacy auth as fallback

#### Phase 4: Full Migration (Week 4-6)
1. Communicate timeline for legacy auth deprecation
2. Identify users still using legacy auth
3. Support user migration (password resets no longer needed)
4. Set deadline for transition
5. After 90%+ migration, disable legacy auth in off-peak hours
6. Monitor for issues
7. If stable for 1 week, remove legacy code (optional)

#### Phase 5: Cleanup (Week 7+)
1. Remove obsolete endpoints
2. Remove feature flags (hard-code SSO as default)
3. Remove legacy login UI
4. Archive legacy authentication code
5. Update documentation to reflect SSO-only

### 10.3 Monitoring and Success Metrics

**Key Metrics**:
- Authentication success rate (target: >99%)
- Authentication failure rate by reason (access denied, Microsoft error, technical error)

**Operational Alerts**:
- Spike in login failures over baseline
- Token validation failures above threshold
- Access denied events spike after rollout
- Microsoft OIDC callback errors

**Business Success Indicators**:
- Percentage of active users signing in through Microsoft SSO
- Reduction in password-reset or credential-support tickets
- No regression in admin-managed authorization behavior
- No unauthorized access incidents caused by SSO role leakage

## Commit Message Suggestion

Add Microsoft SSO authentication implementation plan
