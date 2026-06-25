# Testing Harness — Wallet.Organization.Api

> Authoritative reference for the test suite. Read this before adding or
> modifying tests. Project-wide rules live in `AGENTS.md`; conventions in
> `.github/copilot-instructions.md`. This file is the single source of truth
> for **how tests are structured, run, and extended**.

---

## 1. Strategy

**Integration tests are the primary coverage.** Unit tests complement for
pure branchy logic only.

| Layer | What it covers | Mechanism |
|---|---|---|
| Integration (primary) | HTTP, auth, multi-tenancy, validators-via-pipeline, DB persistence | `WebApplicationFactory<Program>` + Testcontainers Postgres |
| Unit (complement) | Validators, pure switch/if logic | Direct instantiation + FluentValidation `TestValidate` |

**Rule of thumb:** if the behavior involves DB, HTTP, or DI wiring, write an
integration test. If it's a deterministic function with no I/O and ≥3
decision points, a unit test is acceptable.

### Conventions

- **AAA pattern** with a blank line between Arrange / Act / Assert.
- **No order dependence.** xUnit creates a fresh `IClassFixture<>` per test
  class; per-test isolation is via `TRUNCATE … RESTART IDENTITY CASCADE`.
- **One behavior per test.** `[Theory] + [MemberData]` for table-driven cases.
- **Mocks are scoped to unit tests.** Integration tests use real services.

---

## 2. Test layout

```
src/Tests/
├── Wallet.Organization.Tests.csproj   # packages + project refs + xunit.runner.json copy
├── xunit.runner.json                  # parallelism disabled (Testcontainers constraint)
├── Common/                            # infrastructure — never put test cases here
│   ├── PostgresFixture.cs             # IAsyncLifetime; one container per collection
│   ├── ApiFactory.cs                  # WebApplicationFactory<Program>; swaps DbContext + config
│   ├── IntegrationTestBase.cs         # IClassFixture<PostgresFixture>; HTTP/JWT/scope helpers
│   ├── JwtTestHelper.cs               # mints HS256 tokens matching app's signing key
│   ├── TestDataSeeder.cs              # static helpers for User / Transaction
│   └── UnitTestBase.cs                # marker base + convention reminder
├── Unit/                              # unit tests (no I/O)
│   └── Domain/
│       ├── Command/v1/<Feature>/...ValidatorTests.cs
│       └── Command/v1/ForecastEngine/ForecastDateRangeTests.cs   # pure branchy
└── Integration/                       # integration tests (HTTP + DB)
    └── Api/
        ├── Auth/{SignUp,SignIn,RefreshToken}Tests.cs
        ├── Transaction/{Create,Update,Delete,Search,SearchById}Tests.cs
        └── Forecast/ForecastTests.cs
```

**Namespace convention:** `Wallet.Organization.Tests.<Subfolder>` for tests;
`Wallet.Organization.Tests.Common` for shared infrastructure.

---

## 3. Lifecycle — what happens per test

```
[CollectionFixture: PostgresFixture]
        │  one Postgres 16-alpine container per collection
        │  deterministic name: wallet-org-tests-<guid:N>
        ▼
[ApiFactory(Postgres.ConnectionString)]
        │  overrides DbContextOptions<AppDbContext> + AppDbContext registrations
        │  in-memory config layer: DatabaseConnections / JwtConfig / Security
        │  calls Database.EnsureCreatedAsync() at host boot
        ▼
[IntegrationTestBase : IClassFixture<PostgresFixture>, IAsyncLifetime]
        │  InitializeAsync → factory up + EnsureCreated + TRUNCATE Banks, Payments, Transactions, Users
        │  DisposeAsync  → factory down
        ▼
[Your test : Fact / Theory]
        │  CreateClient()         — anonymous
        │  CreateAuthenticatedClient(userId, role)  — Bearer JWT
        │  NewScope()              — for AppDbContext / IPasswordHasher
        ▼
```

**Why TRUNCATE instead of fresh DB per test:** Testcontainers gives one fresh
DB per collection. `TRUNCATE … RESTART IDENTITY CASCADE` clears tables
between tests in the same class while keeping the container alive.

**Table names** (read from `AppDbContext` DbSets, not guessed):
`Banks`, `Payments`, `Transactions`, `Users`.

---

## 4. Packages & versions

| Package | Version | Why |
|---|---|---|
| `Microsoft.AspNetCore.Mvc.Testing` | 8.0.11 | `WebApplicationFactory<Program>` |
| `Testcontainers.PostgreSql` | 3.10.x | real Postgres per fixture |
| `Npgsql` | 9.0.4 | matches `Infrastructure.Data` |
| `Moq` | 4.20.x | unit-test mocks |
| `FluentAssertions` | 6.12.x | readable assertions |
| `coverlet.collector` | 6.0.x | coverage |
| `Microsoft.NET.Test.Sdk` | 17.8.0 | already pinned |
| `xunit` / `xunit.runner.visualstudio` | 2.5.3 | already pinned |

**Project references:** `Api`, `Domain`, `Infrastructure.Data`,
`CrossCutting.Exceptions`, `CrossCutting.Configuration`.

**`xunit.runner.json`** must be copied to output:

```xml
<ItemGroup>
  <Content Include="xunit.runner.json" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

---

## 5. Running tests

### Prerequisites

- .NET SDK 8.0.x
- Docker daemon reachable (Testcontainers pulls `postgres:16-alpine`)
- Free host port for the Postgres container (random, so usually fine)

### Commands

```bash
# build everything (includes test project)
dotnet build src/Wallet.Organization.Api.sln

# run tests (use --no-build if you just built)
dotnet test src/Tests/Wallet.Organization.Tests.csproj --no-build

# run a single test class
dotnet test src/Tests/Wallet.Organization.Tests.csproj \
  --filter "FullyQualifiedName~SmokeTests"

# verbose output (useful when debugging fixture boot)
dotnet test src/Tests/Wallet.Organization.Tests.csproj \
  --logger "console;verbosity=detailed"

# formatting check (CI mode)
dotnet csharpier --check .
```

### Pre-commit checklist (from `AGENTS.md` §7)

- [ ] `dotnet build src/Wallet.Organization.Api.sln` — 0 new warnings
- [ ] `dotnet test src/Tests/Wallet.Organization.Tests.csproj --no-build` — 0 failures
- [ ] `dotnet csharpier --check .` — clean
- [ ] No production code modified (unless explicitly required)
- [ ] AAA blank-line spacing in every test
- [ ] `[Trait("Category","RequiresDocker")]` or `#if DOCKER` guard added if
      the test depends on Docker availability

**Done means all three exit 0. No partial passes.**

---

## 6. Adding a new integration test

### A. Pick the right folder

`src/Tests/Integration/Api/<Feature>/<Operation>Tests.cs`. Mirror the
controller's namespace.

### B. Inherit `IntegrationTestBase`

```csharp
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Organization.CrossCutting.Configuration.Security;
using Wallet.Organization.Domain.Enum.v1;
using Wallet.Organization.Domain.Interfaces.v1.Security;
using Wallet.Organization.Infrastructure.Data.Context;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Integration.Api.Transaction;

public sealed class CreateTransactionTests : IntegrationTestBase
{
    public CreateTransactionTests(PostgresFixture postgres) : base(postgres) { }

    [Fact]
    public async Task Should_CreateTransaction_When_PayloadIsValid()
    {
        // Arrange
        var user = await SeedUserAsync();
        var client = CreateAuthenticatedClient(user.Id, RoleEnum.User);
        var payload = new { Description = "Café", Date = "2025-01-15" };

        // Act
        var response = await client.PostAsJsonAsync("/api/transactions", payload);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        await using var scope = NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Transactions.Should().ContainSingle(t => t.UserId == user.Id);
    }

    private async Task<User> SeedUserAsync()
    {
        await using var scope = NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        return await TestDataSeeder.SeedUserAsync(db, hasher);
    }
}
```

### C. Coverage checklist (per operation)

For every operation under test, the matrix from
`.kimchi/docs/implementation-plan.md` requires:

- [ ] Happy path → expected 2xx, body shape verified
- [ ] Every validation rule (one `[Fact]` per rule, or `[Theory]`)
- [ ] Auth guard (anonymous → 401; wrong role → 403 if applicable)
- [ ] Every domain error path mapped to its 4xx code
- [ ] DB assertion (row exists / not, with correct `UserId`)
- [ ] Multi-tenancy (when entity has `_userContext` filter): seed two users,
      prove caller sees only its own rows

### D. Common pitfalls

| Pitfall | Fix |
|---|---|
| Test sees other test's data | `TRUNCATE` already runs in `InitializeAsync`; check your seed code isn't double-inserting |
| JWT 401 on authenticated call | `AppSettings.JwtConfig.SecretKey` in `ApiFactory` must equal the one `JwtTestHelper` reads (both come from the same in-memory config) |
| `Transaction` filter hides rows | Use `IgnoreQueryFilters()` only with explicit justification (per `AGENTS.md` §3.2) — for negative-path tests, seed two users instead |
| `DbContext` disposed during assertion | `await using var scope = NewScope();` per assertion |
| `IPasswordHasher` returns different hash each call | Salt is random per call — same password + same salt = same hash; store the salt with the user |

---

## 7. Adding a new unit test

Use when the SUT is a pure function or `AbstractValidator<T>` with no I/O.

```csharp
using FluentAssertions;
using FluentValidation.TestHelper;
using Wallet.Organization.Domain.Command.v1.Transaction;
using Wallet.Organization.Tests.Common;

namespace Wallet.Organization.Tests.Unit.Domain.Command.v1.Transaction;

public sealed class CreateTransactionValidatorTests : UnitTestBase
{
    private readonly CreateTransactionValidator _sut = new();

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Should_HaveError_When_DescriptionIsEmpty(string? description)
    {
        // Arrange
        var cmd = new CreateTransactionCommand { Description = description! };

        // Act
        var result = _sut.TestValidate(cmd);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Description);
    }
}
```

**Test the validator directly, not via the MediatR pipeline.** The pipeline
is exercised by integration tests.

---

## 8. JWT helper contract

`JwtTestHelper.MintAccessToken(userId, email, role, sessionId?)` produces an
HS256 token using `AppSettings.JwtConfig.SecretKey`. Claims emitted:

| Claim | Source |
|---|---|
| `ClaimTypes.NameIdentifier` | `userId.ToString()` |
| `ClaimTypes.Email` | `email` |
| `ClaimTypes.Name` | `email` (UserContext reads this as `Username`) |
| `ClaimTypes.Role` | `role.ToString()` |
| `sessionId` (custom) | `sessionId?.ToString()` — only if provided |

Matches `UserContext.UserId/Email/Username/SessionId` extraction in
`src/Api/Infrastructure/UserContext.cs`.

---

## 9. Environment quirks

| Symptom | Cause | Fix |
|---|---|---|
| Test hangs at startup | Docker daemon unreachable | `docker ps` from the same shell |
| `InvalidOperationException: Postgres connection string not found` | `ApiFactory` in-memory config didn't apply before `AddDatabase` | `AddDatabase` reads `IConfiguration.Get<AppSettings>()` — order is fine because `AddInMemoryCollection` runs in `ConfigureAppConfiguration` before services are built |
| `JwtTestHelper` throws `NullReferenceException` on `JwtConfig` | `AppSettings` not registered | `ApiFactory` keeps the production `AddAppSettings` registration; the in-memory config overrides `JwtConfig:*` |
| Two Postgres containers port-clash | xUnit parallelism not disabled | Confirm `xunit.runner.json` is in `bin/Debug/net8.0/` after build |
| `TRUNCATE … RESTART IDENTITY CASCADE` fails on `Banks` | DB schema not yet created | `ApiFactory.InitializeDatabaseAsync` runs `EnsureCreatedAsync`; check the host actually started |

---

## 10. Phase plan reference

Implementation order is fixed by `.kimchi/docs/implementation-plan.md`:

| Phase | Scope | Status |
|---|---|---|
| 1 | Test infrastructure (Common/, fixtures, smoke) | ✅ implemented (unverified in this sandbox — see AGENTS.md) |
| 2 | Validator unit tests | pending |
| 3 | Auth integration tests | pending |
| 4 | Transaction integration tests | pending |
| 5 | Forecast refactor + tests | pending |

**Do not skip phases.** Phase 2-5 depend on the Phase 1 infrastructure
(`IntegrationTestBase`, `ApiFactory`, `JwtTestHelper`, `TestDataSeeder`).

---

## 11. Out of scope (per the project plan)

- E2E browser tests
- Load / stress tests
- Mutation / contract tests against a real Postgres cluster (Testcontainers only)
- Snapshot tests (project doesn't use them; introducing them = silent scope expansion)
- Removing `Mapper/v1/Sample.cs` placeholder
