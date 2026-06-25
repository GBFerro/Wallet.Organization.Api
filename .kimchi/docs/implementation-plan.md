# Implementation Plan — Project Test Suite

## Goal

Establish a complete test suite for `Wallet.Organization.Api` following the repo's
testing strategy (integration-primary, unit-complement for pure branchy logic).

Current state: `src/Tests/` contains only `UnitTest1.cs` (empty placeholder).
The Domain layer has 7 commands + 2 queries across 3 controllers.

## Test Strategy (from project rules)

- **Integration tests are primary coverage.** Real HTTP via `WebApplicationFactory`,
  real Postgres via Testcontainers. Per AGENTS.md §3 hard rules, multi-tenancy and
  auth guards are best validated end-to-end.
- **Unit tests are a complement** for pure branchy logic (≥3 decision points, no
  I/O). Reserved for the Forecast date-switch (sensitive money area) and validators.
- AAA pattern with blank lines between Arrange/Act/Assert.
- No order dependence. Fresh state per test (Testcontainers gives us a fresh DB
  per fixture).
- Coverage checklist per operation: happy path, every validation rule, auth guard,
  every domain error, DB / outbound-call assertion.

## Project Layout (target)

```
src/Tests/
├── Wallet.Organization.Tests.csproj    (update: add packages, project refs)
├── Common/
│   ├── ApiFactory.cs                   (WebApplicationFactory<Program>)
│   ├── PostgresFixture.cs              (Testcontainers lifetime)
│   ├── IntegrationTestBase.cs          (HTTP client + JWT + scoped services)
│   ├── UnitTestBase.cs                 (Moq helpers + AAA scaffolding)
│   ├── JwtTestHelper.cs                (mint test tokens, decode claims)
│   └── TestDataSeeder.cs               (seed users, transactions, etc.)
├── Unit/
│   ├── Domain/
│   │   ├── Command/v1/{Auth,Transaction,Forecast}/...ValidatorTests.cs
│   │   └── Command/v1/ForecastEngine/ForecastDateRangeTests.cs   (pure branchy)
│   └── (handler unit tests omitted — these touch DI; covered by integration)
└── Integration/
    └── Api/
        ├── Auth/SignUpTests.cs
        ├── Auth/SignInTests.cs
        ├── Auth/RefreshTokenTests.cs
        ├── Transaction/CreateTransactionTests.cs
        ├── Transaction/UpdateTransactionTests.cs
        ├── Transaction/DeleteTransactionTests.cs
        ├── Transaction/SearchTransactionTests.cs
        ├── Transaction/SearchTransactionByIdTests.cs
        └── Forecast/ForecastTests.cs
```

## Packages to add to `src/Tests/Wallet.Organization.Tests.csproj`

- `Microsoft.AspNetCore.Mvc.Testing` 8.0.x — `WebApplicationFactory<Program>`
- `Testcontainers.PostgreSql` 3.x — real Postgres per fixture
- `Npgsql` 9.0.x — connection string builder
- `Moq` 4.20.x — handler unit tests + per-test overrides
- `FluentAssertions` 6.12.x — readable assertions
- `Microsoft.EntityFrameworkCore.InMemory` 9.0.x — alternative for fast read-only coverage
  (used in DataSource tests where migration-based Postgres would be overkill)
- `coverlet.collector` 6.0.x (already present) — coverage

Project references: `Api`, `Domain`, `Infrastructure.Data`, `CrossCutting.Exceptions`,
`CrossCutting.Configuration`.

## Phases

### Phase 1 — Test Infrastructure (no test cases)

**Builder agent scope:** multi-file package tier (150k tokens).

- Update `Tests.csproj` with packages + project references
- Implement `Common/PostgresFixture.cs` (xUnit `IAsyncLifetime` — boots a Postgres
  container, exposes `ConnectionString`, disposes on fixture teardown)
- Implement `Common/ApiFactory.cs` (`WebApplicationFactory<Program>` that overrides
  `ConfigureWebHost` to swap DB connection string + use Testcontainers)
- Implement `Common/IntegrationTestBase.cs` (collection-fixture pattern — every test
  class shares one factory, fresh DB schema per test via `Respawn` or a simple
  `TRUNCATE … RESTART IDENTITY CASCADE`)
- Implement `Common/JwtTestHelper.cs` (mints tokens against the same signing key the
  app uses; exposes `GetAuthenticatedClient(userId, role)`)
- Implement `Common/TestDataSeeder.cs` (creates `User`, optionally `Transaction`
  rows directly via `AppDbContext`, returns the created IDs)
- Implement `Common/UnitTestBase.cs` (just asserts the convention — AAA, blank lines,
  `Mock<>` setup helpers)
- Delete `UnitTest1.cs`
- Add `xunit.runner.json` with `parallelizeTestCollections: false` (Testcontainers
  cannot share a container across parallel collections safely)
- Verify: `dotnet build` clean, `dotnet test` runs (zero tests but zero failures)

**Acceptance criteria:**
- `dotnet build src/Wallet.Organization.Api.sln` exits 0
- `dotnet test src/Tests/Wallet.Organization.Tests.csproj --no-build` exits 0 with
  zero tests, zero failures
- A trivial smoke test (`ApiFactory.CreateClient().GetAsync("/swagger")` returns 200
  or redirect) is included to prove the WAF can boot with Testcontainers

### Phase 2 — Validator Unit Tests (pure, fast)

**Builder agent scope:** multi-file package tier.

For every validator that has rules:
- `CreateTransactionValidatorTests.cs` — Description: empty / 251 chars / boundary;
  Date: default / explicit
- `UpdateTransactionValidatorTests.cs` — same shape
- `DeleteTransactionValidatorTests.cs` — Id: `Guid.Empty` rejected
- `SignInValidatorTests.cs` — first add rules (NotEmpty Email, NotEmpty Password,
  EmailAddress format), then test
- `SignUpValidatorTests.cs` — first add rules (NotEmpty + EmailAddress + min length
  for password), then test
- `RefreshTokenValidatorTests.cs` — first add rules (NotEmpty token), then test
- `SearchTransactionsValidatorTests.cs` — date range, page size
- `SearchTransactionByIdValidatorTests.cs` — `Guid.Empty` rejected
- `ForecastValidatorTests.cs` — Period is enum (no rules needed unless adding range)

Each file uses `[Theory]` + `[MemberData]` for table-driven cases. Per AGENTS.md §3.3
the validators live in the MediatR pipeline; tests target FluentValidation directly,
not via the pipeline.

**Acceptance criteria:**
- One test file per validator under `Unit/Domain/Command|Query/v1/.../`
- Each rule has at least one pass + one fail case
- Tests pass under `dotnet test`

**Notes on missing rules:** `SignInValidator`, `SignUpValidator`, and
`RefreshTokenValidator` are empty shells today. The builder will first add the
necessary `RuleFor(...)` clauses (NotEmpty, EmailAddress, min length), then test
them. This is required for the auth integration tests in Phase 3 to be meaningful
(see coverage checklist: validation rules must be covered).

### Phase 3 — Integration Tests: Auth slice

**Builder agent scope:** multi-file package tier, **complex** (DB fixture
lifecycle, JWT minting, multi-test scenarios).

- `Auth/SignUpTests.cs` — happy path (201, body shape, JWT returned); duplicate
  email (409 / domain error); invalid email (400 — validator); missing password
  (400); short password (400); DB assertion (User row exists with hashed password,
  not the plaintext)
- `Auth/SignInTests.cs` — happy path (200, tokens); unregistered email (400 /
  `AuthUserNotRegistered`); wrong password (400 / `AuthInvalidCredentials`); invalid
  email (400); DB assertion (no extra rows, last-login untouched — depends on impl)
- `Auth/RefreshTokenTests.cs` — happy path (200, new tokens); malformed token (400);
  revoked/expired token (401)

**Acceptance criteria:**
- Coverage checklist satisfied for every auth operation
- All tests pass under `dotnet test`
- Each `[Fact]` includes AAA blank-line spacing and uses
  `IntegrationTestBase.CreateClient` (no shared mutable state between tests)

### Phase 4 — Integration Tests: Transaction slice

**Builder agent scope:** multi-file package tier, **complex** (multi-tenancy
filter, auth guard, CRUD lifecycle).

- `Transaction/CreateTransactionTests.cs` — happy (201); Description > 250 chars
  (400); missing Date (400); missing auth → 401; DB assertion (row inserted with
  `_userContext.UserId`, NOT another user's)
- `Transaction/UpdateTransactionTests.cs` — happy (202); not-found (404 /
  `TransactionNotFound`); cross-tenant (404 — global query filter excludes);
  invalid Description (400)
- `Transaction/DeleteTransactionTests.cs` — happy (202); not-found (404);
  cross-tenant (404)
- `Transaction/SearchTransactionTests.cs` — happy (returns only caller's rows);
  date filter; empty result (returns empty list, not 404); auth guard
- `Transaction/SearchTransactionByIdTests.cs` — happy (200); not-found (404);
  cross-tenant (404); auth guard

**Acceptance criteria:**
- Multi-tenancy verified: seed two users, each can only see their own rows
- `TransactionController` `[Authorize(Policy = Policies.UserOrAdmin)]` is enforced
- All domain errors mapped to 4xx codes per `ErrorCatalog`

### Phase 5 — Integration Tests: Forecast + Forecast date unit tests

**Builder agent scope:** multi-file package tier.

Two parts:

**A. Refactor for testability:** Extract the pure date-range logic out of
`ForecastHandler.Handle` into a static method:

```csharp
internal static class ForecastDateRange
{
    public static DateOnly ResolveEndDate(DateOnly startDate, PeriodEnum period) =>
        period switch { ... };
}
```

`ForecastHandler` calls `ForecastDateRange.ResolveEndDate(START_DATE, request.Period)`
instead of inlining the switch. Handler still owns the data-source call.

**B. Unit tests for `ForecastDateRange`** (the strategy's "pure branchy logic in a
sensitive area"):
- One `[Theory]` per `PeriodEnum` value
- Boundary cases: `START_DATE.Month == 1`, `6`, `7` for `ThisSemester`; `1`, `4`,
  `8`, `12` for `ThisQuarter`; `1`, `3`, `6`, `9`, `12` for `ThisTrimester`
- All 8 `PeriodEnum` values covered; default → `START_DATE`

**C. Integration test for Forecast:**
- `Forecast/ForecastTests.cs` — happy paths for each `Period` (200, dates in
  expected range); auth guard (401)

**Acceptance criteria:**
- Date-range logic fully unit-tested (no integration test depends on the calendar
  edge cases)
- Handler refactor is a no-op at runtime (same `Task<Result<ForecastResponse>>`)
- All tests pass

## Concurrency / Lifecycle Notes

- **PostgresFixture** is an `IAsyncLifetime` xUnit collection fixture; one container
  per collection. Disposal kills the container.
- **ApiFactory** wraps the fixture's connection string and exposes `CreateClient()`.
- **Respawn** is **not** required — a fresh container per fixture means no shared
  data. Per-test isolation is achieved because each test class gets a fresh
  collection via `IClassFixture<>`.
- **Test parallelism:** xUnit collection parallelism is disabled in
  `xunit.runner.json` because Testcontainers cannot safely run multiple containers
  on the same Docker daemon in parallel without port conflicts.

## Test Order / Plan Self-Validation

This plan is ordered: Phase 1 produces infrastructure consumed by Phases 2–5. Phases
2–5 are sequenced because they touch the same `Tests.csproj` and depend on shared
helpers from Phase 1. Phases 2–5 themselves touch disjoint files and could run in
parallel — but to keep agent prompts focused and avoid token contention, run them
sequentially.

## Risks & Open Questions

- **ForecastHandler refactor** (Phase 5A) is the only change to production code. If
  the user objects to the extraction, fall back to integration-only coverage of the
  date logic. Flag this when Phase 5 starts.
- **`SignInValidator`, `SignUpValidator`, `RefreshTokenValidator`** are currently
  empty. Phase 2 adds the rules. If the API contract forbids rejecting empty
  passwords, the builder must stop and ask before adding the rule.
- **JWT signing key in tests** must match the dev `appsettings.json`. Builder must
  read `CrossCutting.Configuration/Models/AppSettings/JwtConfig.cs` and align.

## Build / Verify (per AGENTS.md §4)

After each phase:

```bash
dotnet build src/Wallet.Organization.Api.sln
dotnet test src/Tests/Wallet.Organization.Tests.csproj --no-build
dotnet csharpier --check .
```

All three must exit 0 before the phase is marked complete.

## Out of Scope

- E2E browser tests
- Load/stress tests
- Mutation / contract tests against the real Postgres cluster (Testcontainers only)
- Snapshot tests (the project doesn't use them today; introducing them would be
  silent scope expansion)
- Removing the `Mapper/v1/Sample.cs` placeholder
