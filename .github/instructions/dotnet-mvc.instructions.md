---
description: "Use when building or reviewing ASP.NET Core MVC controllers, views, view models, and server-rendered web workflows in .NET 8."
name: ".NET MVC Standards"
applyTo:
  - "**/Views/**/*.cshtml"
  - "**/Controllers/**/*.cs"
  - "**/ViewModels/**/*.cs"
  - "**/Areas/**/*.cshtml"
---
# .NET MVC Standards

## Scope
- Applies to ASP.NET Core MVC server-rendered applications.
- Use alongside shared engineering rules in `dotnet-engineering-standards.instructions.md`.

## MVC Separation of Concerns

### DO
- Keep controllers orchestration-focused.
- Use dedicated ViewModels, not domain entities, for views.
- Move business rules into services/application layer.

### DON'T
- Do not put business logic in views or controller actions.
- Do not bind views directly to persistence entities.

## Controller Rules

### DO
- Use explicit action method signatures and model binding attributes.
- Validate `ModelState` and return meaningful error views.
- Use PRG (Post-Redirect-Get) for form submission flows.
- Use async actions for I/O operations.

### DON'T
- Do not keep long, multi-responsibility controller actions.
- Do not use TempData/ViewBag as primary data contracts.

## View Rules

### DO
- Keep Razor views presentational.
- Use tag helpers and strongly typed HTML helpers.
- Encode output by default and sanitize user-provided rich content.

### DON'T
- Do not issue database access from views.
- Do not embed complex conditional business logic in `.cshtml`.

## Security

### DO
- Require anti-forgery protection on state-changing actions.
- Enforce authentication/authorization per area/action.
- Validate file uploads (size, extension, content type).

### DON'T
- Do not disable anti-forgery for convenience.
- Do not trust hidden fields for authorization-critical values.

## Performance

### DO
- Use output or response caching where safe.
- Keep view models lean and query only required fields.
- Avoid synchronous blocking on request path.

### DON'T
- Do not render oversized model graphs.
- Do not perform expensive computations in views.

## Testing Expectations

### DO
- Add unit tests for controllers/services with edge cases.
- Add integration tests for auth flows, model validation, and routing.
- Maintain at least 70% line coverage in critical MVC/application components.

## Good vs Bad

### Bad
```csharp
[HttpPost]
public IActionResult Save(Order order)
{
    _db.Orders.Add(order);
    _db.SaveChanges();
    return View("Success", order);
}
```

### Good
```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Save(CreateOrderViewModel model, CancellationToken ct)
{
    if (!ModelState.IsValid)
    {
        return View(model);
    }

    var orderId = await _orders.CreateAsync(model, ct);
    TempData["OrderCreated"] = "Order created successfully.";
    return RedirectToAction(nameof(Details), new { id = orderId });
}
```

## Review Gate
- Controllers are thin and architecture boundaries are respected.
- Views are presentation-only and ViewModels are used.
- Anti-forgery, auth, and validation protections are in place.
- Form workflows use PRG and robust error handling.
- Tests cover routing, validation failures, and auth-sensitive paths.
