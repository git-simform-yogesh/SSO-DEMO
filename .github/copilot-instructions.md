# Project Guidelines

## Core References

- Treat `.github/instructions/domain-rules.md` as the source of truth for domain behavior, entity relationships, workflow safety, reporting constraints, and legacy naming rules.
- For C#, .NET, solution, project, and JSON work, follow `.github/instructions/dotnet-engineering-standards.instructions.md`.
- For ASP.NET Core MVC controllers, views, and server-rendered workflows, also follow `.github/instructions/dotnet-mvc.instructions.md`.
- For ASP.NET Core Web API endpoints, controllers, DTOs, and API infrastructure, also follow `.github/instructions/dotnet-web-api.instructions.md`.

## Working Rules

- Apply the referenced instruction files based on the files and feature area being changed.
- When multiple referenced instruction files apply, satisfy all of them and use the most specific file for area-specific behavior.
- Prefer minimal, targeted changes that preserve existing repository patterns and business workflows.
- Do not normalize or rename legacy business fields casually; follow the domain-rules guidance before changing shared models, stored procedure contracts, or reporting fields.
- Keep authentication, authorization, billing, resident lifecycle, reporting, and Salesforce-related workflows consistent with the documented repository rules.

## Implementation Expectations

- Keep controllers thin and preserve layer boundaries.
- Keep API contracts explicit and avoid exposing persistence entities directly.
- Maintain secure defaults for authentication, authorization, logging, configuration, and secret handling.
- Add or update tests when behavior changes materially, following the standards documents for scope and depth.

## Instruction Priority

1. Use `.github/instructions/domain-rules.md` for business-domain constraints.
2. Use `.github/instructions/dotnet-engineering-standards.instructions.md` for shared .NET engineering practices.
3. Use `.github/instructions/dotnet-mvc.instructions.md` for MVC-specific work.
4. Use `.github/instructions/dotnet-web-api.instructions.md` for Web API-specific work.