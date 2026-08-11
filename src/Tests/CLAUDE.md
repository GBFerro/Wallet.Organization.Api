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

Commented-out code is the extreme case of the same rule. `Common/WalletApiFactory.cs` and `Integration/Api/Transaction/CreateTransactionTest.cs` are still entirely commented out; git keeps the history, and those blocks no longer compile against the current types. Revive them or delete them — do not leave them.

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
- `Unit/Api/`, `Integration/Api/Auth/`, `Integration/Api/Transaction/`.

## What to test where

- **Domain services** (`Services/v1/Forecast/*`) are pure and static — test them directly, no mocks. Highest value per line; new financial logic belongs there and should be covered there.
- **Handlers** — substitute the ports (`I*DataSource`, `IUserContext`, `IJwtService`) with NSubstitute. Cover the happy path plus at least one `Result.Failure` path, and assert on `result.IsSuccess` / `result.Errors[0].Code`, not on exceptions — handlers don't throw for control flow.
- **Anything time-dependent** — inject a fake `TimeProvider` rather than relying on `TimeProvider.System`. This is the whole reason the forecast code takes one.
- **Validators** — table-driven `[Theory]` + `[MemberData]`; assert the **`ErrorCode`**, not message text (text lives in the catalog and varies by culture).

## Integration tests: one live suite, one dormant scaffold

**Live:** `Common/AuthApiFactory.cs` + `Integration/Api/Auth/SignUpTest.cs`. The factory boots the real API through `WebApplicationFactory<Program>` and swaps **only `IAuthDataSource`** for `Common/InMemoryAuthDataSource.cs`. Everything else is real: routing, model binding, the MediatR pipeline with its validators, `PasswordHasher`, the `ApiResponse` envelope, and the culture-resolved error catalog. Replacing the port instead of the `DbContext` is what makes it run **without Docker** — nothing in this path resolves `AppDbContext`. Follow this shape for other slices; each test gets its own factory (xUnit builds one class instance per test), so the in-memory store starts empty.

**Dormant:** `Common/WalletApiFactory.cs` and `Integration/Api/Transaction/CreateTransactionTest.cs` are **commented out in their entirety** — the Testcontainers variant, which is the only one that would also cover the Postgres adapters.

That scaffold is a `WebApplicationFactory<Program>` + Testcontainers Postgres (`postgres:16-alpine`) that swaps `IUserContext` for a mutable `TestUserContext` stub (`AuthenticateAs(userId)` / `SignOut()`) — the right design, since that stub is what drives `AppDbContext`'s multi-tenant query filters. Reviving it requires fixing at least:

- it references `WalletDbContext`; the real type is **`AppDbContext`**
- the commented tests mix `factory` and `_factory` and use route `/api/v1/transaction`; the actual route is **`/api/transactions`**
- `Testcontainers.PostgreSql` needs a working Docker daemon on the machine running the tests

`Api/Program.PublicForTesting.cs` (`public partial class Program`) is what lets `WebApplicationFactory<Program>` resolve the entry point — keep that file.

One commented assertion documents a real open bug: an anonymous request returns 500 rather than 401, because handlers fail with `Error.Custom(ErrorCatalog.Unauthorized)` whose code doesn't match `nameof(ErrorType.Unauthorized)` in `BaseController.ToStatusCode`. Fix the switch before asserting 401.
