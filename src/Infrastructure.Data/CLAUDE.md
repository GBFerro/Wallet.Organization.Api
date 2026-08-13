# CLAUDE.md — `src/Infrastructure.Data`

EF Core / PostgreSQL adapter. Implements the `I*DataSource` ports declared in `src/Domain/Interfaces/v1/DataSource/`. See the repo root `CLAUDE.md` for stack, commands, and cross-cutting rules.

## Multi-tenancy is automatic — and load-bearing

`AppDbContext` takes `IUserContext` and applies **global query filters** scoped to the current user:

```csharp
modelBuilder.Entity<Transaction>().HasQueryFilter(t => t.UserId == _userContext.UserId);
modelBuilder.Entity<Payment>().HasQueryFilter(p => p.Transaction!.UserId == _userContext.UserId);
modelBuilder.Entity<Bank>().HasQueryFilter(b => b.Payment!.Transaction!.UserId == _userContext.UserId);
```

This is why DataSource queries don't filter by user themselves. Consequences:

- Call `IgnoreQueryFilters()` only with explicit justification, and **never** against user-supplied input.
- A new entity that belongs to a user needs its own filter in `OnModelCreating` — otherwise it leaks across tenants.
- `AppDbContext` is **Scoped** and depends on a Scoped `IUserContext`; never resolve it from a Singleton (use `IServiceScopeFactory`).

`User` is deliberately unfiltered — auth needs to look up users before a tenant exists. **`RefreshTokenSession` is unfiltered for the same reason**, even though it carries a `UserId`: the refresh endpoint is anonymous, so `IUserContext.UserId` is still null when the lookup runs and a tenant filter would make every refresh miss.

## Enums are stored as strings

`ConfigureConventions` applies `HaveConversion<string>()` to `TransactionType`, `PaymentMethodType`, `CardType`, `RecurrenceType`, `Role`. **Renaming an enum member is a data-breaking change**; reordering is harmless.

## Layout

| Folder | Contents |
|---|---|
| `Entities/` | plain POCOs (`Transaction`, `Payment`, `Bank`, `User`, `RefreshTokenSession`) — no attributes, no behavior |
| `Configurations/` | `IEntityTypeConfiguration<T>` per entity, applied by `ApplyConfigurationsFromAssembly` |
| `Context/` | `AppDbContext` |
| `Mapper/v1/` | hand-rolled entity ↔ domain-model mapping |
| `Postgres/` | the `I*DataSource` implementations |
| `Migrations/` | baseline `20260807004719_InitialMigration` + model snapshot |
| `Shared/` | `DataSourceBase` |
| `Seed/` | `DatabaseSeeder` — development sample data, reached only via `dotnet run --project src/Api -- --seed` |

Entity *shape* (keys, lengths, relations) goes in `Configurations/`, never as attributes on the POCO.

## DataSource conventions

Implementations take `AppDbContext` via primary constructor and inherit `DataSourceBase`:

```csharp
public class TransactionDataSource(AppDbContext context)
    : DataSourceBase, ITransactionDataSource
```

- **Map at the boundary.** Ports exchange domain models, so every method converts through `Mapper/v1/` (`TransactionMapper.ToEntity` / `.ToDomain`, which uses the model's `Restore` factory). Never return an EF entity to a handler. Mapping is **hand-rolled by design** — do not introduce AutoMapper/Mapster.
- **`.AsNoTracking()` on reads.** Track only when loading to mutate before `SaveChangesAsync`.
- **Eager-load the aggregate** with `.Include(t => t.Payment).ThenInclude(p => p!.BankInfo)` — the `!` is intentional (`MA0191` is disabled repo-wide for exactly this).
- **`DataSourceBase.ExecuteAsync`** wraps an operation and converts *any* exception into `DatasourceException(ErrorCatalog.DatasourceUnexpected)`. Note that current DataSources inherit it but mostly don't route through it.
- Accept `CancellationToken cancellationToken = default` and pass it down.
- Registration is manual: a new DataSource must be added to `Api/Infrastructure/Extensions/DataSourceExtensions.cs` (Scoped).

## Migrations

Append-only. Never edit an applied migration — add a new one. Always pair `Up` with `Down`, and give a default when adding a non-nullable column. If a new column participates in tenancy, update the query filter in the same change.

```bash
dotnet ef migrations add <Name> --project src/Infrastructure.Data --startup-project src/Api
dotnet ef migrations script --idempotent --project src/Infrastructure.Data --startup-project src/Api
```

## Known gaps in this layer

Verify before relying on any of these:

- **`Postgres/UserDataSource.cs` carries no working implementation** of `IUserDataSource`, and the port is absent from `DataSourceExtensions`. Implementing it means writing it against `UserModel` plus a mapper — the port exchanges domain models, never entities — and then registering it.
- **`TransactionDataSource.UpdateTransactionAsync`** loads the entity but never assigns to it: it calls `SaveChangesAsync` and returns `true` without applying any change.
- **`TransactionDataSource.SearchTransactionsAsync(CancellationToken)`** has an inverted guard (`if (!entry.Count.Equals(0)) return [];`) — it returns empty precisely when rows were found.
