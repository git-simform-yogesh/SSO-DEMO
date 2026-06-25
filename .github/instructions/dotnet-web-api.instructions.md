---
description: "Use when building or reviewing ASP.NET Core Web API endpoints, controllers, minimal APIs, DTOs, and API infrastructure in .NET 8."
name: ".NET Web API Standards"
applyTo:
  - "**/*Api*/**/*.cs"
  - "**/*WebApi*/**/*.cs"
  - "**/Controllers/**/*.cs"
  - "**/Contracts/**/*.cs"
  - "**/Dtos/**/*.cs"
  - "**/Program.cs"
---
# .NET Web API Standards

## Scope
- Applies to HTTP APIs built with ASP.NET Core in .NET 8.
- Use alongside shared engineering rules in `dotnet-engineering-standards.instructions.md`.

## API Design

### DO
- Use URL segment versioning only (`/api/v1/...`).
- Use resource-oriented routes and HTTP verbs correctly.
- Return typed responses and consistent status codes.
- Validate request models at the boundary.
- Use RFC 7807 Problem Details for all error responses.

### DON'T
- Do not expose EF entities directly over HTTP.
- Do not mix business logic inside controllers.
- Do not return 200 for failed operations.

## Controller and Endpoint Rules

### DO
- Keep controllers thin; delegate to application services that use repositories.
- Pass `CancellationToken` through all async calls.
- Use `[ApiController]` behavior and explicit route constraints.

### DON'T
- Do not block async code with `.Result` or `.Wait()`.
- Do not create action-style routes when a resource route is possible.

## Security

### DO
- Require authentication by default and apply policy-based authorization.
- Validate and sanitize external input.
- Enforce per-endpoint authorization requirements.

### DON'T
- Do not log tokens, secrets, or sensitive payloads.
- Do not allow anonymous access to sensitive endpoints.

## Observability

### DO
- Use structured logging with correlation/trace IDs.
- Log request outcome metadata (duration, status, route, correlation id).

### DON'T
- Do not use string concatenation in logs.

## Performance

### DO
- Make I/O paths fully async.
- Paginate collection endpoints.
- Use caching on stable read-heavy endpoints.

### DON'T
- Do not return unbounded collections.
- Do not issue N+1 database queries.

## Testing Expectations

### DO
- Add unit tests for validators, services, repositories, and domain rules.
- Add integration tests for endpoint behavior, auth, and error contracts.
- Maintain at least 70% line coverage in critical API/application components.

## Good vs Bad

### Bad
```csharp
[HttpPost("CreateOrderNow")]
public IActionResult Create(Order entity)
{
    var saved = _db.Orders.Add(entity);
    _db.SaveChanges();
    return Ok(saved.Entity);
}
```

### Good
```csharp
[ApiController]
[Route("api/v{version:apiVersion}/orders")]
[ApiVersion("1.0")]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpPost]
    [Authorize(Policy = "orders.write")]
    public async Task<ActionResult<OrderCreatedResponse>> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken ct)
    {
        var result = await _orderService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.OrderId, version = "1.0" }, result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "orders.read")]
    public async Task<ActionResult<OrderResponse>> GetById(Guid id, CancellationToken ct)
    {
        var order = await _orderService.GetByIdAsync(id, ct);
        return Ok(order);
    }
}
```

## Review Gate
- API uses URL segment versioning.
- Validation and Problem Details are implemented consistently.
- AuthZ is explicit and least-privilege.
- Async and cancellation are propagated correctly.
- Test coverage and integration tests are present for changed behaviors.
