# Microsoft SSO Authentication with Admin-Managed Roles and Minimal Default Access

## User Story

As an authorized application user,
I want to sign in using my Microsoft account,
so that I can securely access the system through SSO while my application access level continues to be managed by an admin.

## Description

The system must replace the current username/password login with Microsoft Single Sign-On for authentication only. After successful authentication, the application must determine access using its existing internal user and role records. Role assignment, role changes, and permission updates will remain an administrative responsibility and must not be automatically derived from Microsoft SSO token claims in this phase.

This change must preserve secure authentication, support existing authorized users, and minimize disruption during the transition from the legacy authentication model. Existing internal authorization behavior must remain the source of truth after login.

If a valid internal user exists but no explicit role is assigned, the system must allow access using a predefined minimal default access level.

## Acceptance Criteria

### AC1
Given a user is not authenticated
When the user selects sign-in
Then the system shall start authentication using Microsoft SSO
And the system shall not prompt for a custom application username and password

### AC2
Given a user successfully authenticates with Microsoft SSO
When the authenticated identity matches an authorized internal application user
Then the system shall grant access according to that user's existing internal role and permission assignments

### AC3
Given a user successfully authenticates with Microsoft SSO
When the user is signed in
Then the system shall use token-based authentication for session establishment
And the token shall not be used to assign or modify application roles

### AC4
Given a user successfully authenticates with Microsoft SSO
When the user has an existing internal role assignment maintained by an admin
Then that internal role assignment shall continue to control authorization behavior after login

### AC5
Given a user successfully authenticates with Microsoft SSO
When the user has a valid internal application account but no explicitly assigned role
Then the system shall allow the user to sign in with the predefined minimal default access level

### AC6
Given a user signs in with the minimal default access level
When the user attempts an action outside that access level
Then the system shall deny the action

### AC7
Given a user successfully authenticates with Microsoft SSO
When the user has no valid internal application account or no authorized access record
Then the system shall deny access
And the user shall receive a clear access-denied message

### AC8
Given a valid first-time SSO login occurs
When the Microsoft identity matches an internal user record already prepared or approved by an admin
Then the system shall allow access using the internally assigned role and permissions
And if no explicit role exists, the system shall apply the minimal default access level

### AC9
Given a valid first-time SSO login occurs
When no internal user mapping exists for that Microsoft identity
Then the system shall deny access
And the system shall not auto-create roles or permissions from SSO claims

### AC10
Given an admin updates a user's role or permission in the application
When that user logs in through Microsoft SSO afterward
Then the updated internal role or permission shall be applied during authorization

### AC11
Given a user is authenticated through Microsoft SSO
When the user attempts an action restricted by application permissions
Then the system shall allow or deny the action based on the admin-managed internal role configuration or the minimal default access level

### AC12
Given a user logs out
When logout completes
Then the authenticated application session shall end
And protected resources shall no longer be accessible without signing in again

## Edge Cases

- A user successfully authenticates with Microsoft SSO but has no internal user mapping
- A user has a valid internal account but no explicit role assignment
- A user signs in with the minimal default access level and attempts a restricted action
- A user was previously authorized internally but has since been deactivated by an admin
- A user authenticates with a Microsoft account that is valid but not associated with an authorized internal account
- A user logs out in one browser tab and attempts to continue using another open tab
- A user's session expires while accessing a protected page
- A user attempts to use the retired custom username/password login path

## Business Rules

- Microsoft SSO is used for authentication only
- Application roles and permissions are managed manually by an admin
- SSO token claims must not automatically create, change, or remove internal roles
- Successful Microsoft authentication does not by itself grant access to the application
- Access requires both valid SSO authentication and a valid internal application user record
- If an authorized internal user has no explicit role, the system must assign a predefined minimal default access level
- The minimal default access level must be more restrictive than any admin-assigned elevated role
- Existing internal authorization behavior remains the source of truth after SSO login

## Assumptions

- The application already has an internal user store or authorization record used by admins
- Admins will continue to create, update, and deactivate user roles manually
- No automatic role provisioning from Azure AD groups, claims, or token attributes is planned in this phase
- First-time SSO access is allowed only when a valid internal mapping already exists or has been prepared by an admin
- A predefined minimal default access level exists or will be defined by the business

## Dependencies

- Microsoft identity platform availability for authentication
- Azure Active Directory tenant configuration
- Internal user record mapping between Microsoft identity and application user
- Existing admin workflow for user and role management
- Definition of the minimal default access level
- User-facing messaging for access denied, unauthorized access, and logout outcomes

## Definition of Done

- Acceptance criteria satisfied
- Happy path, first-time login, failure scenarios, logout, and session handling are covered
- Business rules, assumptions, and dependencies are documented
- No unresolved ambiguity remains in authentication flow, authorization ownership, or minimal default access behavior
- Story is testable without implementation-specific interpretation