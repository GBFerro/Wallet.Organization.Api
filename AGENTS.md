# Agent Rules — Wallet.Organization.Api

This file is auto-injected into every kimchi session in this repo. Keep it short and operational. The canonical, detailed convention reference is `.github/copilot-instructions.md` — point at it, don't duplicate it.

---

## 1. Stack at a glance

- .NET 8 (C# 12), ASP.NET Core Web API
- EF Core 9.0.8 + Npgsql 9.0.4 (PostgreSQL)
- MediatR 12.5.0 (CQRS via `IResultRequest<T>` / `IResultHandler<TRequest, TResponse>`)
- FluentValidation 11.9.1 (wired into MediatR pipeline via `ValidationBehavior`)
- JWT auth (Microsoft.AspNetCore.Authentication.JwtBearer 8.0.22)
- xUnit (assumed) in `src/Tests`
- **csharpier** is the formatter (configured in repo root) — let it format, don't hand-format.

For full conventions (entity design, DataSource patterns, JWT config, DI registration, error catalog, etc.) read `.github/copilot-instructions.md`. Treat it as authoritative.

---

## 2. Project layout (one line per layer)

```
src/
├── Api/                         Web layer: Controllers + DI extensions + Program.cs
├── Domain/                      CQRS: Command/, Query/, Entities/, RequestDTO/, ResponseDTO/, Enum/, Interfaces/, Mapper/, Models/ — all versioned v1/, v2/, ...
├── Infrastructure.Data/         EF Core DbContext + Migrations + Postgres DataSources
├── Infrastructure.Service/      External service clients
├── CrossCutting.Configuration/  Strongly-typed AppSettings binding
├── CrossCutting.Exceptions/     Result<T> pattern + Error/Warning + Exception types
└── Tests/                       xUnit test project
```

**Namespace convention:** `Wallet.Organization.{Layer}.{Feature}.v{N}` — never flatten `v1` out of the namespace.

---

## 3. Hard rules — never violate

1. **Result pattern is mandatory.** All handler returns are `Task<Result<T>>` / `Task<Result>`. Handlers never `throw` for control flow. The only exceptions caught in business logic are validation/explicit domain exceptions that map to `Error.BadRequest` etc.
2. **Multi-tenant query filter is automatic.** `Transaction` (and any other entity with `_userContext` filter) has a global query filter — call `IgnoreQueryFilters()` only with explicit justification, and never on user-supplied input.
3. **Validators belong in the MediatR pipeline.** Add `<YourFeature>Validator : AbstractValidator<TCommand>`. Pipeline runs them via `ValidationBehavior<,>`. Do not validate inside controllers.
4. **`AsNoTracking()` on every read query.** Loading for update is the only case where tracking is correct.
5. **`IUserContext` is the source of identity.** Never read `HttpContext.User` directly inside a handler — go through `_userContext.UserId`.
6. **DbContext is scoped, never injected into a singleton.** If you need a singleton to hit the DB, wrap it in a factory.
7. **Migrations are append-only.** Never edit an applied migration. New column → new migration. If you must rename, add a migration that copies data, then a follow-up that drops the old column.

---

## 4. Build, test, format

```bash
# Build everything
dotnet build src/Wallet.Organization.Api.sln

# Run tests (always before claiming done)
dotnet test src/Tests/Wallet.Organization.Tests.csproj --no-build

# Format (csharpier)
dotnet csharpier .
# or: dotnet csharpier --check .  (CI mode)
```

**A task is "done" only when `dotnet build` succeeds AND `dotnet test` passes AND `dotnet csharpier --check .` passes.** No exceptions. Do not declare success based on partial checks.

---

## 5. Operational discipline (kimchi-specific)

These rules apply to every agent — Builder, Reviewer, Fixer, Plan — operating in this repo. They are **not** optional.

### 5.1 Test-driven development
- For any non-trivial behavior change, **write the failing test first**. Red → green → refactor.
- A "trivial behavior change" means: renaming, formatting, comment edits, adding a constant.
- Everything else (new endpoint, new validation rule, new DataSource method, new pipeline behavior) gets a test first.
- Existing tests must keep passing. Don't delete tests to make a new one pass — fix the implementation.

### 5.2 Verification before completion
- "I changed the code" is not a verification. Run `dotnet test` and paste the relevant output.
- "It compiles" is `syntactic` verification only — load-bearing logic needs a `test` or `smoke` verification.
- If a verify command fails, do **not** silently weaken the test to make it pass. Stop and report.

### 5.3 Subagent delegation
- When delegating to a Builder/Reviewer subagent, **always paste this file's path** (`AGENTS.md`) into the prompt so the subagent reads it before starting. Subagents start with fresh context.
- Chunk work so each chunk touches disjoint files and produces something the next chunk consumes. Domain → Data → Api is the natural order.
- Parallel chunks only when they share no files and don't reference each other's output. For this repo, almost nothing is parallel — the layered architecture forces sequencing.

### 5.4 The Intent Boundary
- If the user asked for a **review**, no code edits. Produce a findings document.
- If the user asked for a **plan**, no code edits. Produce a spec.
- If the user asked for a **build/execute**, tests are mandatory.
- Do not silently expand scope. If you discover a refactor is needed, mention it; do not bundle it.

### 5.5 Git
- Stage files explicitly: `git add path/to/file.cs`. Never `git add -A` / `git add .`.
- Default branch is detected dynamically (do not hardcode `main` / `master`). Use `git symbolic-ref refs/remotes/origin/HEAD --short | sed 's/origin\///'` to discover.
- Never `--no-verify`, never `--force` on protected branches, never amend a published commit unless the user explicitly asks.
- When a command may invoke an editor (`git rebase`, `git commit`, `git merge --squash`), set `GIT_EDITOR=true` to prevent hangs.

---

## 6. EF Core / migrations

- Always pair `Up` with `Down`. Always provide a default value when adding a non-nullable column.
- New multi-tenant column → check whether it should join the global query filter. If yes, update `OnModelCreating` AND verify no existing tests rely on cross-user rows.
- Before running a migration against a real DB, run it against the test DB and snapshot the schema (`dotnet ef migrations script --idempotent`).
- For breaking schema changes: feature-flag the code path, ship the migration, then remove the flag in a follow-up.

---

## 7. Testing checklist (per PR)

Before requesting review:

- [ ] Handler unit test covers happy path + at least one failure path
- [ ] Validator test covers every rule (use `[Theory]` + `[MemberData]` for table-driven cases)
- [ ] DataSource test against in-memory or testcontainer Postgres
- [ ] Integration test for the controller endpoint if HTTP behavior matters (status codes, auth)
- [ ] `dotnet build` clean (zero warnings except pinned 3rd-party ones)
- [ ] `dotnet test` green
- [ ] `dotnet csharpier --check .` clean

---

## 8. Where to find things (search seeds)

- Add a new endpoint feature → `Skill("add-endpoint")` (see `.kimchi/skills/add-endpoint/`)
- Schema change → `Skill("ef-migration")` (see `.kimchi/skills/ef-migration/`)
- Auth/JWT policy → `src/Api/Infrastructure/Extensions/AuthenticationExtensions.cs` + `Policies.cs`
- DI registration → `src/Api/Infrastructure/Extensions/` (one extension method per concern)
- Error catalog → `src/Api/catalog.pt-br.json` / `catalog.en-us.json`
- Result / Error / Warning types → `src/CrossCutting.Exceptions/`
- DbContext + filters → `src/Infrastructure.Data/Context/AppDbContext.cs`
- **Test infrastructure / how to write tests** → `.github/testing-harness.md` (authoritative)
- **Test phase plan** → `.kimchi/docs/implementation-plan.md`

---

## 9. Don't do

- Don't add new top-level NuGet packages without checking what's already in use (MediatR, EF Core, FluentValidation, JWT, Swashbuckle, Npgsql — that's the canonical set).
- Don't introduce AutoMapper, Mapster, or any mapper library — the existing `Mapper/` folder is hand-rolled.
- Don't add a Singleton that depends on a Scoped service. Use `IServiceScopeFactory` instead.
- Don't change the global query filter without an explicit migration plan and a regression test.
- Don't write `async void`. Don't `.Result` or `.Wait()` on tasks. Always `await`.
- Don't return raw `IActionResult` from handlers — controllers do that. Handlers return `Result<T>`.
- Don't commit `appsettings.Development.json` secrets, JWT signing keys, or connection strings.
