# CLAUDE.md — `src/Tests`

Single test project covering every layer. See the repo root `CLAUDE.md` for stack, commands, and cross-cutting rules.

```bash
dotnet test src/Tests/Wallet.Organization.Tests.csproj
dotnet test src/Tests/Wallet.Organization.Tests.csproj --filter "FullyQualifiedName~ForecastWindowTest"
dotnet test src/Tests/Wallet.Organization.Tests.csproj --filter "FullyQualifiedName~Domain.Command.v1.Forecast"
```

## Toolchain

**xUnit v3** (not v2) + **Shouldly** assertions + **NSubstitute** mocks + **Bogus** fakers, with `coverlet.collector` for coverage. `Xunit` is a global `using` via the csproj, so test files don't import it.

xUnit v3 specifics that bite: pass **`TestContext.Current.CancellationToken`** to any call that takes a token, and `IAsyncLifetime` uses `ValueTask` (not `Task`) for `InitializeAsync` / `DisposeAsync`.

## Naming and language — not optional

**Everything in this project is written in English: test method names, comments, XML docs, and custom assertion messages.** Production code carries Portuguese in places (exception text, catalog messages, some comments); tests do not follow it. A suite that mixes languages is unreadable in the runner output, which is the one place these names actually get read.

Test methods follow **`Method_WhenCondition_ShouldExpectation`**:

```csharp
Handle_WhenUserIsNotAuthenticated_ShouldReturnUnauthorizedFailure
Occurrences_WhenMonthlyAnchoredOn31st_ShouldClampToLastDayOfShorterMonth
Calculate_ShouldCarryClosingBalanceIntoNextDayOpening   // no condition: omit the When
```

`Method` is the member under test, so a `--filter "FullyQualifiedName~Calculate_"` selects everything about one behaviour. `CA1707` (no underscores in member names) is suppressed **only** in this project's csproj for exactly this reason — the rule still applies to production code.

## Comments are the exception

**Write a comment only when the code cannot carry the meaning itself.** The test name states the behaviour, the arrange/act/assert states the mechanics, and named variables state intent. A comment that restates any of those is noise that goes stale.

Before writing one, try the cheaper fix first: rename the test, extract a named constant, or make the assertion explicit. `// jan, feb, mar, apr` next to `Count.ShouldBe(4)` is a symptom — assert the four dates instead and the comment disappears.

A comment earns its place when it carries something no amount of naming can:

- **Non-obvious platform behaviour** — `AddMonths` clamping 31 Jan to 28 Feb.
- **Why a specific literal** — where `90` comes from, why the window ends in 2030.
- **A trap in the test itself** — an iterator only throws once enumerated, so the assertion has to consume it.
- **Why the test exists at all** — a case a previous implementation got wrong, or a guard that duplicates a validator on purpose.

Delete the rest. The commented-out code still sitting in `Common/` and `Integration/` is the end state of ignoring this: git already keeps history, and those blocks no longer compile.

## Layout

`Unit/` mirrors the source tree — `Unit/Domain/Command/v1/<Feature>/<Feature>HandlerTest.cs`, `Unit/Domain/Services/v1/Forecast/<Service>Test.cs`. Mirror it when adding tests.

- `Unit/Builders/` — shared fixtures. Build test data here rather than inline, so slices stay consistent.
  - `TransactionFakers` — Bogus, **fixed seed**, and the generated data satisfies `PaymentModel.Create`'s invariants. Pick enum values directly; never `PickRandom("SomeName")` + `TryParse`, because the compiler cannot check the string and a wrong name silently becomes the fallback. That exact bug made these tests fail ~54% of runs.
  - `ForecastBuilders` — transactions for the forecast engine, built via `Restore` so tests can express states `Create` rejects.
  - `TestErrors` — `Error` instances by code.
- `Unit/Domain/Command/v1/Forecast/` — `ForecastHandlerTest`, `ForecastWindowTest`.
- `Unit/Domain/Services/v1/Forecast/` — `RecurrenceExpanderTest`, `ForecastCalculatorTest`.
- `Unit/Api/`, `Integration/Api/Transaction/`.

## What to test where

- **Domain services** (`Services/v1/Forecast/*`) are pure and static — test them directly, no mocks. Highest value per line; new financial logic belongs there and should be covered there.
- **Handlers** — substitute the ports (`I*DataSource`, `IUserContext`, `IJwtService`) with NSubstitute. Cover the happy path plus at least one `Result.Failure` path, and assert on `result.IsSuccess` / `result.Errors[0].Code`, not on exceptions — handlers don't throw for control flow.
- **Anything time-dependent** — inject a fake `TimeProvider` rather than relying on `TimeProvider.System`. This is the whole reason the forecast code takes one.
- **Validators** — table-driven `[Theory]` + `[MemberData]`; assert the **`ErrorCode`**, not message text (text lives in the catalog and varies by culture).

## Integration tests are dormant

`Common/WalletApiFactory.cs` and `Integration/Api/Transaction/CreateTransactionTest.cs` are **commented out in their entirety**. Don't assume integration coverage exists.

The scaffold is a `WebApplicationFactory<Program>` + Testcontainers Postgres (`postgres:16-alpine`) that swaps `IUserContext` for a mutable `TestUserContext` stub (`AuthenticateAs(userId)` / `SignOut()`) — the right design, since that stub is what drives `AppDbContext`'s multi-tenant query filters. Reviving it requires fixing at least:

- it references `WalletDbContext`; the real type is **`AppDbContext`**
- the commented tests mix `factory` and `_factory` and use route `/api/v1/transaction`; the actual route is **`/api/transactions`**
- `Testcontainers.PostgreSql` needs a working Docker daemon on the machine running the tests

`Api/Program.PublicForTesting.cs` (`public partial class Program`) is what lets `WebApplicationFactory<Program>` resolve the entry point — keep that file.

One commented assertion documents a real open bug: an anonymous request returns 500 rather than 401, because handlers fail with `Error.Custom(ErrorCatalog.Unauthorized)` whose code doesn't match `nameof(ErrorType.Unauthorized)` in `BaseController.ToStatusCode`. Fix the switch before asserting 401.
