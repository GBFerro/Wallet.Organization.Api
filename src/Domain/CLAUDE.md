# CLAUDE.md — `src/Domain`

The center of the dependency graph: CQRS feature slices, rich domain models, pure domain services, and the port interfaces other layers implement. **This project references no infrastructure** — only `CrossCutting.Exceptions`, MediatR, and FluentValidation. Keep it that way. See the repo root `CLAUDE.md` for stack, commands, and cross-cutting rules.

Everything user-facing is versioned: `Command/v1/`, `Query/v1/`, `Models/v1/`, `Interfaces/v1/`, `Services/v1/`, `Shared/v1/`, `RequestDTO/v1/`. Never flatten `v1` out of a namespace; a breaking change gets a sibling `v2` folder.

## Feature slices (CQRS)

Every feature is a self-contained folder under `Command/v1/<Feature>/` or `Query/v1/<Feature>/` with the same four files:

| File | Shape |
|---|---|
| `<Feature>Command.cs` / `<Feature>Query.cs` | `sealed record : IResultRequest<TResponse>` |
| `<Feature>Validator.cs` | `sealed class : AbstractValidator<TCommand>` |
| `<Feature>Handler.cs` | `IResultHandler<TCommand, TResponse>` |
| `<Feature>Response.cs` | typically a static `FromModel(...)` |

`Interfaces/v1/ResultMediatr/` defines the two marker abstractions that make the `Result<T>` wrapper implicit:

```csharp
public interface IResultRequest<TResponse> : IRequest<Result<TResponse>> { }
public interface IResultHandler<TRequest, TResponse>
    : IRequestHandler<TRequest, Result<TResponse>>
    where TRequest : IResultRequest<TResponse> { }
```

Existing slices: `CreateTransaction`, `UpdateTransaction`, `DeleteTransaction`, `ForecastEngine`, `SignUp`, `SignIn`, `RefreshToken` (commands); `SearchTransaction`, `SearchTransactionById` (queries). A slice may add a local `Mapper/` subfolder when the response shape is non-trivial (see `ForecastEngine/Mapper/ForecastMapper.cs`).

Handlers and validators are **assembly-scanned by the Api layer** (`MediatrExtensions`, `PipelineExtensions`), so a new slice added here is wired up automatically — no DI edit needed. A new *port* interface does need a registration in `Api/Infrastructure/Extensions/DataSourceExtensions.cs`.

### Handler rules

- Return `Task<Result<T>>`; **never throw for control flow**. Failure is `Result<T>.Failure(Error.X(...))`.
- Inject ports (`I*DataSource`, `IUserContext`, `IJwtService`, `TimeProvider`) — never a `DbContext` or anything from `Infrastructure.Data`.
- Guard identity explicitly where relevant:
  ```csharp
  if (!userContext.IsAuthenticated || userContext.UserId is null)
      return Result<T>.Failure(Error.Custom(ErrorCatalog.Unauthorized));
  ```
- Orchestrate, don't calculate: resolve inputs → call a domain service or model factory → call a port → map to response. Business math belongs in `Services/v1/`.

### Validator rules

Set `.WithErrorCode(ErrorCatalog.X)`, **not** `.WithMessage(...)` — the actual text is resolved from the catalog by request culture at response time. Nested objects use the `When(...)` + extracted-`Action` pattern:

```csharp
RuleFor(x => x.Payment).NotNull().WithErrorCode(ErrorCatalog.PaymentRequired);
When(x => x.Payment is not null, ValidatePayment());
```

Any new error code must be added to **both** catalog JSONs in `CrossCutting.Exceptions/Catalog/`.

## Domain models (`Models/v1/`)

Rich, not anemic. The shape is consistent across `TransactionModel`, `PaymentModel`, `BankModel`, `UserModel`:

- private setters, private constructor
- static **`Create(...)`** — enforces invariants, throws `ArgumentException` on violation, generates the `Id`
- static **`Restore(...)`** — rehydration from persistence, takes an existing `Id`, no invariant re-check side effects
- behavior methods for mutation (`UpdateDetails`, `SetPayment`)

Always go through the factories — never `new` a model or mutate field-by-field. Infrastructure mappers use `Restore`; handlers use `Create`.

`Models/v1/Settings/` is different in kind: plain config POCOs (`AppSettings` → `DatabaseConnections`, `Security`, `JwtConfig`) bound from configuration in `Program.cs`.

`Models/v1/Forecast/` holds the forecast engine's data shapes (`ForecastModel`, `ForecastDataSetModel`, `DailyProjectionModel`, `ProjectedEntryModel`).

## Domain services (`Services/v1/`)

**Pure, static, dependency-free calculation** — directly unit-testable with no mocks. This is where financial logic belongs, not in handlers. The forecast engine:

- `ForecastWindow.For(today, period)` — maps a `Period` to a `DateRange` via a `FrozenDictionary<Period, PeriodSpec>`; distinguishes calendar-aligned buckets (`RestOfQuarter`/`Semester`/`Year`) from rolling ones (`NextThree`/`Six`/`TwelveMonths`). Throws `ArgumentOutOfRangeException` for unsupported periods; `IsSupported` exists for validators to check first.
- `RecurrenceExpander.Occurrences(...)` — lazily yields occurrence dates for a `RecurrenceType`, bounded by `installments` and `untilExclusive`.
- `ForecastCalculator.Calculate(range, data)` — folds a dataset into the projection.

`Services/v1/Security/RefreshTokenHasher.Hash` is the other one: refresh tokens are persisted only as a SHA-256 digest, so `SignIn` and `RefreshToken` both go through it and the raw token never reaches the database.

`ForecastHandler` shows the intended orchestration: resolve "today" from `TimeProvider` → `ForecastWindow.For` → fetch via `IForecastDataSource` → `ForecastCalculator.Calculate` → `ForecastMapper.ToResponse`. Note it hardcodes `TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo")`.

**Time always comes from the injected `TimeProvider`**, never `DateTime.Now` — that's what keeps forecast tests deterministic.

## Ports (`Interfaces/v1/`)

| Namespace | Interfaces | Implemented in |
|---|---|---|
| `DataSource` | `ITransactionDataSource`, `IForecastDataSource`, `IAuthDataSource`, `IRefreshTokenSessionDataSource`, `IUserDataSource` | `Infrastructure.Data/Postgres` |
| `Context` | `IUserContext` | `Api/Infrastructure/UserContext.cs` |
| `Security` | `IJwtService`, `IPasswordHasher` | `CrossCutting.Configuration/Security` |
| `ResultMediatr` | `IResultRequest<T>`, `IResultHandler<TReq,TRes>` | (marker abstractions) |

Port methods exchange **domain models** (`UserModel`, `TransactionModel`), never EF entities — that boundary is what keeps this project infrastructure-free.

`IUserDataSource` is declared but has **no live implementation** and is not registered in DI. Don't inject it without implementing and registering it first.

## Other folders

- `Enum/` — `TransactionType`, `PaymentMethodType`, `CardType`, `RecurrenceType`, `Role`, `Period`, `ExpenseBucket`, `ErrorType`. **Persisted as strings** by `AppDbContext.ConfigureConventions`, so renaming a member is a data-breaking change; reordering is harmless. `ErrorType` names are what `BaseController.ToStatusCode` switches on.
- `Shared/v1/Constants/` — `Policies` (`Admin`/`User`/`UserOrAdmin`), `CustomClaimTypes` (`SessionId`), `TokenTypes` (`ACCESS`/`REFRESH`, written to the JWT `typ` header and validated on both sides).
- `Shared/v1/ValueObjects/` — `DateRange` (created via `DateRange.Create`, end-exclusive), `AuthTokens` (the issued pair plus the refresh token's expiry), `RefreshTokenPrincipal` (what a validated refresh token yields).
- `RequestDTO/v1/Data/` — filter DTOs passed *into* ports, e.g. `TransactionFilters`.
- `Extensions/` — small enum helpers (`PaymentMethodTypeExtensions`).
