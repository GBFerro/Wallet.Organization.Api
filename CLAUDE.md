# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Per-layer guidance lives in a `CLAUDE.md` inside each project folder and is loaded automatically when you work in that folder: `src/Api`, `src/Domain`, `src/Infrastructure.Data`, `src/CrossCutting.Exceptions`, `src/CrossCutting.Configuration`, `src/Tests`. This file holds only what is true across all of them.

## Stack & commands

.NET 10 (`Nullable=enable`, `ImplicitUsings=enable`, `AnalysisMode=Recommended` + Meziantou.Analyzer), ASP.NET Core Web API, EF Core + Npgsql (PostgreSQL), MediatR, FluentValidation, JWT bearer, xUnit v3 + Shouldly + NSubstitute + Bogus. **csharpier** is the formatter (`printWidth: 88`) — let it format, don't hand-format.

```bash
dotnet build src/Wallet.Organization.Api.sln
dotnet run --project src/Api/Wallet.Organization.Api.csproj
dotnet test src/Tests/Wallet.Organization.Tests.csproj

# Single test / class
dotnet test src/Tests/Wallet.Organization.Tests.csproj --filter "FullyQualifiedName~ForecastWindowTest"

csharpier format .            # format (global dotnet tool; `dotnet csharpier` does not exist)
csharpier check .             # CI gate — run from the repo root so .csharpierrc applies

dotnet ef migrations add <Name> --project src/Infrastructure.Data --startup-project src/Api
dotnet ef database update --project src/Infrastructure.Data --startup-project src/Api

# Sample data for manual testing: migrates, seeds 3 users + 200 transactions, exits
# without serving. Skips when users already exist; --reset wipes first.
dotnet run --project src/Api -- --seed
dotnet run --project src/Api -- --seed --reset
```

A change is done only when build + tests + `csharpier check` all pass. These are computational feedback, not opinions — run them rather than predicting their result. See `src/Tests/CLAUDE.md` for what that implies day to day.

## Layer map

Dependency direction is strictly inward: `Api → Domain ← Infrastructure.Data`, with both cross-cutting projects available to everyone. **Domain references no infrastructure** — it owns port interfaces that Infrastructure implements and Api wires up.

| Project | Role | Details |
|---|---|---|
| `src/Api` | HTTP surface + composition root | [`src/Api/CLAUDE.md`](src/Api/CLAUDE.md) |
| `src/Domain` | CQRS features, models, domain services, ports | [`src/Domain/CLAUDE.md`](src/Domain/CLAUDE.md) |
| `src/Infrastructure.Data` | EF Core adapters for Domain's DataSource ports | [`src/Infrastructure.Data/CLAUDE.md`](src/Infrastructure.Data/CLAUDE.md) |
| `src/CrossCutting.Exceptions` | `Result<T>`, `Error`/`Warning`, i18n error catalog | [`src/CrossCutting.Exceptions/CLAUDE.md`](src/CrossCutting.Exceptions/CLAUDE.md) |
| `src/CrossCutting.Configuration` | `JwtService`, `PasswordHasher` | [`src/CrossCutting.Configuration/CLAUDE.md`](src/CrossCutting.Configuration/CLAUDE.md) |
| `src/Tests` | Unit + integration tests (Testcontainers) | [`src/Tests/CLAUDE.md`](src/Tests/CLAUDE.md) |
| `src/Infrastructure.Service` | External service clients — **empty scaffold** (`Class1.cs`), not wired into DI | — |

## Cross-cutting rules

**Namespace convention:** `Wallet.Organization.{Layer}.{Feature}.v{N}` — never flatten `v1` out of the namespace. New/breaking versions get a sibling `v2` folder + namespace, not a rename in place.

**Result pattern is mandatory.** Handlers return `Task<Result<T>>` and never throw for control flow. Controllers return `IActionResult` via `BaseController` helpers; handlers never return `IActionResult`.

**Adding a feature touches layers in order:** Domain (command/validator/handler/response + port interface) → Infrastructure.Data (port implementation + mapper) → Api (controller action + DI registration) → catalog JSONs for any new error code. Each layer's `CLAUDE.md` has the specifics.

**Analyzer rules elevated to error on purpose** (`.editorconfig`):
- `MA0011` / `MA0074` — missing `IFormatProvider`; and `MA0132` — implicit `DateTime`→`DateTimeOffset`. These exist because of a past `03/04` month/day parsing bug. Always pass an explicit `CultureInfo`/`IFormatProvider`.
- `MA0042` / `MA0134` — blocking calls in async methods. No `async void`, no `.Result`, no `.Wait()`.

**`<summary>` belongs to the API surface only.** XML doc comments exist here for one purpose: documenting the HTTP API, so they live in `src/Api`'s controllers and nowhere else. Everywhere else — handlers, validators, models, domain services, ports, infrastructure — use plain `//` comments when a comment is warranted at all. Never convert an explanatory comment into a `<summary>` just because it sits above a member.

**Commits are atomic and follow [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/).** One commit carries one logical change — a commit that needs "and" to describe it is two commits. Subject is `<type>[(scope)][!]: <description>`, imperative and lowercase; `feat` and `fix` carry their spec meaning, and `build` / `chore` / `ci` / `docs` / `perf` / `refactor` / `style` / `test` cover the rest. Breaking changes take a `!` before the colon **and** a `BREAKING CHANGE:` footer. The scope is the layer or slice (`feat(signup)`, `fix(api)`, `refactor(exceptions)`). Use the body to say why, not what — the diff already says what.

**Branches follow [Conventional Branch](https://conventionalbranch.org/):** `<type>/<description>`, with `feature/`, `bugfix/`, `hotfix/`, `release/` or `chore/`, lowercase alphanumerics separated by single hyphens (`feature/signup-password-rules`). `main` and `development` are the long-lived exceptions.

**Time** comes from an injected `TimeProvider` (registered as `TimeProvider.System`), never `DateTime.Now`.

**Don't add packages casually.** The canonical set is MediatR, EF Core, Npgsql, FluentValidation, JwtBearer, Swashbuckle. No mapping library (AutoMapper/Mapster) — mapping is hand-rolled by design.

## Repo notes

- `AGENTS.md` overlaps with these files but points at paths that don't exist here (`.github/copilot-instructions.md`, `.github/testing-harness.md`, `.kimchi/`). Trust the code and these files over those references.
- `docker-compose.yaml` provisions Redis, Mongo, and RabbitMQ that **no code in `src/` references** — unused boilerplate. Only the `postgres` service matters.
