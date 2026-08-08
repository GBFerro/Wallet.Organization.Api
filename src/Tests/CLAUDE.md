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

## Layout

`Unit/` mirrors the source tree — `Unit/Domain/Command/v1/<Feature>/<Feature>HandlerTest.cs`. Mirror it when adding tests.

- `Unit/Builders/` — shared fixtures: `TransactionFakers` (Bogus, `new Faker("pt_BR")`) and `TestErrors`. Build test data here rather than inline, so slices stay consistent.
- `Unit/Domain/Command/v1/Forecast/` — `ForecastHandlerTest`, `ForecastWindowTest`.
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
