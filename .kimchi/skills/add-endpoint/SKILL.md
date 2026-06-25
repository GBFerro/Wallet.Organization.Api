---
name: add-endpoint
description: Use when adding a new HTTP endpoint to the Wallet.Organization.Api (.NET 8 + MediatR/CQRS). Walks through creating the Command/Query, Handler, Validator, DataSource method, Controller action, and tests in the correct order.
---

# Add a New Endpoint

Playbook for the most common task in this repo: adding a new HTTP endpoint following the project's CQRS layering.

## When to use

- User asks "add an endpoint to X" / "create a Y" / "expose Z via API"
- The feature touches Command/Query → Handler → Validator → DataSource → Controller in that order
- The work is a vertical slice (one feature, multiple layers)

**Don't use for:**
- Pure infrastructure changes (e.g. add caching layer) — those have their own pattern
- DB schema changes — use `Skill("ef-migration")` instead, possibly in combination
- Cross-cutting concerns (auth scheme, rate limiting, telemetry)

## Step 0: Gather inputs

Before any code, answer these (ask the user if unclear):

1. **HTTP verb + route.** E.g. `POST /api/transactions`, `GET /api/transactions/{id}`
2. **Request shape.** Body, query params, route params. What is required vs optional?
3. **Response shape.** Status code on success (201/200/202), body shape on success
4. **Failure modes.** What 4xx codes should be returned? (e.g. 400 validation, 404 not found, 409 conflict)
5. **Authorization.** Which `Policies.Xxx` policy applies?
6. **Multi-tenancy.** Does this touch a tenant-scoped entity (Transaction, etc.)?
7. **Migration needed?** Schema change? If yes, use `Skill("ef-migration")` first or in parallel

If any of these is ambiguous, **stop and ask**. Do not invent.

## Step 1: Read the existing patterns

Before writing a line of code, open these files and read them fully:

- `src/Api/Controller/TransactionController.cs` — the canonical controller shape
- `src/Domain/Command/v1/Transactions/CreateTransactionCommand.cs` (and Handler, Validator, ResponseDTO)
- `src/Domain/Query/v1/Transactions/SearchTransactionsQuery.cs` (and Handler, Validator, ResponseDTO)
- `src/Infrastructure.Data/Postgres/TransactionDataSource.cs` (or wherever the DataSource lives)
- `src/CrossCutting.Exceptions/` — Result, Error, Warning types
- One test file per layer (`Tests/Domain/Command/.../...Tests.cs`, `Tests/Infrastructure.Data/.../...Tests.cs`)

Don't skim. The project has hand-rolled mappers in `Domain/Mapper/` — you need to see the pattern to follow it.

## Step 2: Write the failing test first

Pick the **most load-bearing layer** to test first. Usually handler unit tests:

- `Tests/Domain/{Command|Query}/v1/{Feature}/{Name}HandlerTests.cs`
- AAA pattern, `Mock<IXxxDataSource>` (Moq or NSubstitute — check what the project uses)
- Assert `Result.IsSuccess`, `Result.Data.X`, or `Result.Errors.First().Code`

Then validator tests:

- `Tests/Domain/{Command|Query}/v1/{Feature}/{Name}ValidatorTests.cs`
- `[Theory]` + `[MemberData]` for each `RuleFor(...)` clause
- One row per rule, plus edge cases (empty string, max length + 1, null)

Run the tests. **Confirm they fail for the right reason.** If they fail with compile errors, the test isn't actually testing anything yet — fix the test first.

## Step 3: Implement Domain layer (Command/Query + Handler + Validator + DTOs)

### 3.1 Files to create

```
src/Domain/{Command|Query}/v1/{Feature}/{Name}{Command|Query}.cs
src/Domain/{Command|Query}/v1/{Feature}/{Name}{Command|Query}Handler.cs
src/Domain/{Command|Query}/v1/{Feature}/{Name}{Command|Query}Validator.cs
src/Domain/ResponseDTO/v1/{Feature}/{Name}Response.cs       (if needed)
src/Domain/RequestDTO/v1/{Feature}/{Name}Request.cs         (if needed)
```

### 3.2 The shape

**Command (write):**
```csharp
public class CreateFooCommand : IResultRequest<CreateFooResponse>
{
    public required string Name { get; set; }
    // ... matches RequestDTO if you split them
}
```

**Query (read):**
```csharp
public class SearchFooQuery : IResultRequest<IEnumerable<SearchFooResponse>>
{
    public string? NameFilter { get; set; }
}
```

**Handler — never throws, returns Result:**
```csharp
public class CreateFooHandler : IResultHandler<CreateFooCommand, CreateFooResponse>
{
    private readonly IFooDataSource _dataSource;

    public CreateFooHandler(IFooDataSource dataSource) => _dataSource = dataSource;

    public async Task<Result<CreateFooResponse>> Handle(
        CreateFooCommand request,
        CancellationToken cancellationToken)
    {
        var entity = await _dataSource.CreateFooAsync(MapFoo(request));
        if (entity is null)
            return Result<CreateFooResponse>.Failure(Error.Custom(
                HttpStatusCode.UnprocessableEntity, ErrorCatalog.UnprocessableEntity));
        return Result<CreateFooResponse>.Success((CreateFooResponse)entity);
    }

    private static Foo MapFoo(CreateFooCommand request) => new() { /* ... */ };
}
```

**Validator — every rule, with error message:**
```csharp
public class CreateFooValidator : AbstractValidator<CreateFooCommand>
{
    public CreateFooValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(100).WithMessage("Name must not exceed 100 characters.");
    }
}
```

### 3.3 Check namespace

`namespace Wallet.Organization.Domain.{Command|Query}.v1.{Feature};`

## Step 4: Implement DataSource

### 4.1 Files to create or modify

```
src/Infrastructure.Data/Postgres/{Foo}DataSource.cs   (add method)
src/Domain/Interfaces/v1/{IFooDataSource}.cs          (add method signature)
```

### 4.2 The shape

```csharp
// In IFooDataSource:
public Task<Foo> CreateFooAsync(Foo foo, CancellationToken ct = default);

// In FooDataSource:
public async Task<Foo> CreateFooAsync(Foo foo, CancellationToken ct = default)
{
    return await ExecuteAsync(async () =>
    {
        foo.UserId = (Guid)_userContext.UserId;   // multi-tenant if applicable
        var entry = await _context.Foos.AddAsync(foo, ct);
        await _context.SaveChangesAsync(ct);
        return entry.Entity;
    });
}
```

**Always:** `.AsNoTracking()` on reads, `ExecuteDeleteAsync`/`ExecuteUpdateAsync` for bulk ops, wrap in `ExecuteAsync(...)`.

### 4.3 Register the DataSource (if new)

In `src/Api/Infrastructure/Extensions/` find the `AddDataSources()` extension method and add:

```csharp
services.AddScoped<IFooDataSource, FooDataSource>();
```

## Step 5: Implement Controller action

### 5.1 Modify the controller

Find the right controller (or create one — see existing pattern in `src/Api/Controller/`):

```csharp
[HttpPost]
[ProducesResponseType(typeof(CreateFooResponse), (int)HttpStatusCode.Created)]
public async Task<IActionResult> CreateFoo([FromBody] CreateFooCommand input) =>
    await SendResultAsync(input, HttpStatusCode.Created);
```

For routes with IDs:

```csharp
[HttpGet("{id:guid}")]
[ProducesResponseType(typeof(GetFooResponse), (int)HttpStatusCode.OK)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
public async Task<IActionResult> GetFoo([FromRoute] Guid id) =>
    await SendResultAsync(new GetFooQuery(id), HttpStatusCode.OK);
```

Always set `[Authorize(Policy = Policies.Xxx)]` at the controller level if not already set, or on the action if it differs.

## Step 6: Tests (now make them pass)

You already wrote tests in Step 2. Implement until they pass.

- Handler tests: mock the DataSource, assert on `Result` shape
- Validator tests: run FluentValidation directly, assert on `ValidationFailure.PropertyName` and `ErrorMessage`
- DataSource tests: use `UseInMemoryDatabase(...)` or testcontainers Postgres — never mock `DbContext`
- Integration test (recommended for HTTP routes): `WebApplicationFactory<Program>` + a real `HttpClient`, assert on status code and body shape

## Step 7: Verify (do not skip)

```bash
dotnet build src/Wallet.Organization.Api.sln
dotnet test src/Tests/Wallet.Organization.Tests.csproj --no-build
dotnet csharpier --check .
```

All three must exit 0. Paste the output in your completion summary.

## Step 8: Self-review against the checklist

Before reporting done, walk through `AGENTS.md` sections 3 and 7. The orchestrator's Reviewer will check these independently — better to catch them first.

## Common mistakes

| Mistake | Fix |
|---|---|
| Returning `Task<Foo>` from handler | Must be `Task<Result<Foo>>` |
| `throw new Exception(...)` for "not found" | Return `Result.Failure(Error.NotFound(...))` |
| Forgetting `AsNoTracking()` on a read | Add it; check with `grep -L "AsNoTracking" src/Domain/Query` |
| Validator in controller | Move to `XxxValidator.cs` next to the command |
| `[Authorize]` on a non-controller method | Authorization belongs on controller actions only |
| Hardcoded `"BRL"` / `"USD"` / default value | Use the entity's column default or `HasDefaultValue(...)` |
| `git add .` | `git add path/to/file.cs` — explicit only |
| Skipping `dotnet csharpier .` before commit | Always run formatter before reporting done |

## Related skills

- `Skill("ef-migration")` — if this endpoint changes the DB schema
- `Skill("test-driven-development")` — re-read if you forgot the red-green-refactor loop
- `Skill("systematic-debugging")` — if a test fails for a reason you don't understand
