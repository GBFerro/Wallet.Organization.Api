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

## csharpier is computational feedback

Formatting in this repo is **not a judgement call**. `.csharpierrc` already decided it, so the only way to know whether code is formatted is to run the tool and read what it says:

```bash
csharpier format <path>   # applies the answer
csharpier check <path>    # asks the question; exit code is the answer
```

The tool is installed as a global dotnet tool named `csharpier`. `dotnet csharpier` does **not** exist here: it exits non-zero with "command not found", which by exit code alone is indistinguishable from a genuine formatting failure. A pipeline wired to the wrong command reports red forever without ever having checked anything.

What this changes in practice:

- **Never hand-format to match a style you are inferring.** Write it roughly, run `csharpier format`, keep the output. Reasoning about where a line should wrap is guessing at something the tool computes exactly.
- **Never argue about formatting.** There is no opinion to have; there is a command whose output settles it.
- **Run it from the repo**, not from a scratch copy. `.csharpierrc` sets `printWidth: 88`; outside the repo csharpier silently falls back to its default of 100 and reports differences that do not exist. A formatting check run in the wrong directory is worse than no check, because it produces a confident wrong answer.
- **`csharpier check` is a gate, not advice.** Along with `dotnet build` and `dotnet test`, it either passes or the change is not done.

The same principle applies past formatting: prefer the command that answers the question over the reasoning that predicts the answer. `dotnet test` beats "this should pass", `git diff` beats "I think I only touched X", and a mutation — break the code on purpose, watch which tests fail — beats "this test looks like it covers that".

## Naming and language — not optional

**Everything in this project is written in English: test method names, custom assertion messages, and every identifier.** Production code carries Portuguese in places (exception text, catalog messages); tests do not follow it. A suite that mixes languages is unreadable in the runner output, which is the one place these names actually get read.

Test methods follow **`Method_WhenCondition_ShouldExpectation`** — and with comments off the table (below), the name is the only documentation a failing test gets, so spend the characters:

```csharp
Handle_WhenUserIsNotAuthenticated_ShouldReturnUnauthorizedFailure
Occurrences_WhenMonthlyAnchoredOn31st_ShouldClampToLastDayOfShorterMonth
Calculate_ShouldCarryClosingBalanceIntoNextDayOpening
```

The last one drops `When`: no condition to state. `Method` is the member under test, so a `--filter "FullyQualifiedName~Calculate_"` selects everything about one behaviour. `CA1707` (no underscores in member names) is suppressed **only** in this project's csproj for exactly this reason — the rule still applies to production code.

## No comments — the test has to say it itself

**Tests carry no comments: no `//`, no `<summary>`.** The root `CLAUDE.md` restricts `<summary>` to `src/Api`'s controllers, where it documents the HTTP API; this project has no such surface, and the same standard extends to `//` here. A test that needs prose to be understood is a test that has not been written clearly enough yet.

Everything a comment would have said has a place in the code that does not go stale:

| What you wanted to write | Where it goes instead |
|---|---|
| Which behaviour this pins | The method name — `Method_WhenCondition_ShouldExpectation` is a full sentence, so use it. |
| Why this literal | A named constant: `PasswordMinimumLength`, `DaysInFirstQuarter2026`. |
| Non-obvious platform behaviour | An assertion that shows it — assert the clamped date `28 Feb`, don't narrate that `AddMonths` clamps. |
| Why the test exists at all | A name that says it: `..._ShouldClampToLastDayOfShorterMonth` beats a paragraph above a vague name. |
| A trap in the mechanics | Make it explicit in the arrange/act — materialize the iterator into a named local instead of explaining that it is lazy. |
| A design rationale spanning the suite | This file, or the layer's `CLAUDE.md`. That is what these documents are for. |

When none of those fit, the honest reading is that the test is doing too much — split it, and the two names will carry what the comment was carrying.

## Layout

`Unit/` mirrors the source tree — `Unit/Domain/Command/v1/<Feature>/<Feature>HandlerTest.cs`, `Unit/Domain/Services/v1/Forecast/<Service>Test.cs`. Mirror it when adding tests.

- `Unit/Builders/` — shared fixtures. Build test data here rather than inline, so slices stay consistent.
  - `TransactionFakers` — Bogus, **fixed seed**, and the generated data satisfies `PaymentModel.Create`'s invariants. Pick enum values directly; never `PickRandom("SomeName")` + `TryParse`, because the compiler cannot check the string and a wrong name silently becomes the fallback. That exact bug made these tests fail ~54% of runs.
  - `ForecastBuilders` — transactions for the forecast engine, built via `Restore` so tests can express states `Create` rejects.
  - `AuthFakers` — `SignUpCommand` plus a `PersistedFrom` user built via `Restore`, so its id and `CreatedAt` are ones the handler never chose.
  - `TestErrors` — `Error` instances by code.
- `Unit/Domain/Command/v1/Forecast/` — `ForecastHandlerTest`, `ForecastWindowTest`.
- `Unit/Domain/Services/v1/Forecast/` — `RecurrenceExpanderTest`, `ForecastCalculatorTest`.
- `Unit/Domain/Command/v1/SignUp/` — `SignUpHandlerTest`, `SignUpResponseTest`.
- `Unit/CrossCutting/Exceptions/` — `ErrorCatalogSyncTest` pins `ErrorCatalog`'s constants against the embedded `catalog.*.json` in both directions, so a code added without a translation (or a translation left behind) fails the build instead of reaching the API as a raw key. Adding a locale means adding it to `ShippedCultures` there.
- `Unit/Api/`, `Integration/Api/Auth/`, `Integration/Api/Transaction/`.

## What to test where

- **Domain services** (`Services/v1/Forecast/*`) are pure and static — test them directly, no mocks. Highest value per line; new financial logic belongs there and should be covered there.
- **Handlers** — substitute the ports (`I*DataSource`, `IUserContext`, `IJwtService`) with NSubstitute. Cover the happy path plus at least one `Result.Failure` path, and assert on `result.IsSuccess` / `result.Errors[0].Code`, not on exceptions — handlers don't throw for control flow.
- **Anything time-dependent** — inject a fake `TimeProvider` rather than relying on `TimeProvider.System`. This is the whole reason the forecast code takes one.
- **Validators** — table-driven `[Theory]` + `[MemberData]`; assert the **`ErrorCode`**, not message text (text lives in the catalog and varies by culture).

## Integration tests run against a real Postgres

**No doubles in `Integration/`.** `Common/WalletApiFactory.cs` boots the whole API through `WebApplicationFactory<Program>` against a throwaway `postgres:16-alpine` started by Testcontainers, and the only thing it replaces is `DbContextOptions<AppDbContext>`, pointed at that container. Every layer under test is the production one: routing, model binding, the MediatR pipeline with its validators, `PasswordHasher`, the real `AuthDataSource` and its EF mappers, the `ApiResponse` envelope, and the culture-resolved error catalog.

**This requires a running Docker daemon.** There is no in-memory fallback, on purpose: a stub of an `I*DataSource` re-implements the adapter's semantics from memory and drifts from it silently. A double once compared emails with `OrdinalIgnoreCase` and made a test assert that a differently-cased email was rejected — against Postgres, whose `=` and unique index are case-sensitive, that same request creates a second account.

The schema comes from `Database.MigrateAsync()`, not `EnsureCreated`, so the migrations are exercised too.

Shape to follow for a new slice:

- the factory is an `IClassFixture`, so one container serves the whole class; `ResetAsync()` truncates between tests via `IAsyncLifetime`
- seed and verify through `UseDbAsync` / `QueryAsync`, which hand you the real `AppDbContext` — assert on stored rows, not only on the response body
- `Users` has no query filter, so anonymous flows work; `Transaction`, `Payment` and `Bank` are filtered by `IUserContext.UserId`, so any test touching them has to authenticate first

`Api/Program.PublicForTesting.cs` (`public partial class Program`) is what lets `WebApplicationFactory<Program>` resolve the entry point — keep that file.

`Integration/Api/Auth/SignUpTest.cs` is the worked example. Only the sign-up slice is covered so far; the transaction routes have no integration coverage yet.
