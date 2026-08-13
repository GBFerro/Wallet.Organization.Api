# CLAUDE.md — `src/Api`

HTTP surface **and** the single composition root for the whole solution. See the repo root `CLAUDE.md` for stack, commands, and cross-cutting rules.

## Composition root

`Program.cs` is one fluent chain of extension methods and nothing else. **Every DI registration lives in `Infrastructure/Extensions/`, one file per concern** — add a service by adding/extending the matching extension, never by inlining into `Program.cs`.

| Extension | Registers |
|---|---|
| `AppSettingsExtensions` | `AppSettings` (bound from config before the chain runs) |
| `DatabaseExtensions` | `AppDbContext` / Npgsql |
| `DataSourceExtensions` | `ITransactionDataSource`, `IForecastDataSource`, `IAuthDataSource`, `IRefreshTokenSessionDataSource` → Postgres impls |
| `ContextExtensions` | `IUserContext` → `UserContext` |
| `MediatrExtensions` | assembly scan from `CreateTransactionHandler.Assembly` |
| `PipelineExtensions` | `ValidatorBehavior<,>` + assembly scan of `IValidator<>` |
| `AuthenticationExtensions` | JWT bearer + `Admin`/`User`/`UserOrAdmin` policies |
| `ErrorCatalogExtensions` | `IErrorMessageProvider` + catalog JSONs |
| `DependencyInjectionExtension` | `IPasswordHasher`, `IJwtService`, `TimeProvider.System`, `AuthorizationResultHandler` |
| `CorsExtensions` / `SwaggerExtensions` / `ControllerExtensions` | as named |

Handlers and validators are **assembly-scanned**, so a new feature added inside `src/Domain` is wired automatically — no registration needed. A new *DataSource* is not: add it to `DataSourceExtensions`.

**Lifetimes as registered today:** `IUserContext`, `AppDbContext`, all `I*DataSource` are **Scoped**. `IJwtService`, `IPasswordHasher`, `TimeProvider.System`, `AuthorizationResultHandler` are **Singleton**. Never let a Singleton take a Scoped dependency — use `IServiceScopeFactory`.

`Program.PublicForTesting.cs` exposes the top-level-statement `Program` as `public partial` so `WebApplicationFactory<Program>` can resolve it. Keep it if `Program.cs` changes.

## Controllers

Thin by rule. Inherit `BaseController`, carry `[Authorize(Policy = Policies.UserOrAdmin)]` (or `[AllowAnonymous]` on `AuthController`), and forward straight to MediatR:

```csharp
[HttpPost]
[ProducesResponseType(typeof(CreateTransactionResponse), (int)HttpStatusCode.Created)]
public async Task<IActionResult> CreateTransaction(
    [FromBody] CreateTransactionCommand input,
    CancellationToken cancellationToken
) => await SendResultAsync(input, HttpStatusCode.Created, cancellationToken);
```

Never validate in a controller (that's the pipeline's job) and never read `HttpContext.User` (that's `IUserContext`). When a route param must land on the command, assign it before sending (`input.Id = id;` — see `UpdateTransaction`).

**Controllers are the only place `<summary>` is allowed** (root `CLAUDE.md`). They document the HTTP API, alongside `[ProducesResponseType]`, and Swagger surfaces them. That licence covers `<summary>` on controller actions and nothing further: everywhere else in the solution — including the rest of `src/Api` — the root rule holds, and the default is no comment at all rather than a `//` in place of the `<summary>`.

Current routes: `api/auth` (sign-up / sign-in / refresh-token, anonymous), `api/transactions`, `api/forecast`.

## Response envelope

`BaseController.SendResultAsync` is where the whole HTTP contract is assembled:

1. sends the request through `IMediator`
2. translates every `Error.Message` / `Warning.Message` **code** into text via `IErrorMessageProvider` (they are catalog keys, not prose)
3. wraps into `ApiResponse<T>(Data, Errors, Warnings)`
4. maps `errors[0].Code` → HTTP status through `ToStatusCode`, a switch over `ErrorType` names

**A new `ErrorType` needs a case in `ToStatusCode` or it silently falls through to 500.** This is a known live gap: handlers return `Error.Custom(ErrorCatalog.Unauthorized)` whose code doesn't match `nameof(ErrorType.Unauthorized)`, so unauthenticated requests currently 500 instead of 401.

`SendAsync` / `SendCommandAsync` also exist on `BaseController` but bypass the envelope — prefer `SendResultAsync`.

## Infrastructure pieces

- **`ValidatorBehavior<TRequest,TResponse>`** — MediatR `IPipelineBehavior`. Runs all `IValidator<TRequest>` and turns each failure into `Error.BadRequest(code: nameof(ErrorType.Validation), message: failure.ErrorCode)`, then **reflectively** invokes `Result<T>.Failure(List<Error>)` to build the response. That reflection is why every request type must resolve to a `Result<T>`. The split matters: the **code** has to be an `ErrorType` name or `ToStatusCode` cannot reach 400, so the validator's own `ErrorCode` (a catalog key) rides in the **message** and `BaseController` resolves it once, in the request's culture. Clients therefore branch on the message, not on a per-field code.
- **`UserContext`** — the only place `HttpContext.User` is read. Exposes `UserId`, `Email`, `Username`, `SessionId`, `TraceId`, `IsAuthenticated`, `RequireUserId()`. Also feeds `AppDbContext`'s multi-tenant query filters, so anything registered around it affects data isolation.
- **`GlobalExceptionHandler`** (`IExceptionHandler`) — last-resort 500 envelope; includes `stackTrace` only in Development.
- **`AuthorizationResultHandler`** — customizes authorization failures.
- **Auth** — JWT bearer with `ClockSkew = TimeSpan.Zero`; `OnChallenge` is overridden so a 401 returns the same `Result.Failure` JSON shape instead of an empty body. Policies map to `Role` enum names.
- **Localization** — `UseRequestLocalization` with `pt-br` / `en-us`, default `pt-BR`. This culture is what selects the catalog file at response time.
