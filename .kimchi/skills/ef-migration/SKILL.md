---
name: ef-migration
description: Use when changing the database schema in Wallet.Organization.Api (adding entities, columns, indexes, or changing multi-tenant columns). Walks through migration generation, inspection, testing, and snapshot before applying.
---

# EF Core Migration Workflow

Playbook for schema changes in this repo. Migrations are append-only and never edited after merge — so getting them right the first time matters.

## When to use

- Adding a new entity (DbSet + class + EF mapping)
- Adding/modifying/removing columns on existing entities
- Adding indexes (including composite and unique)
- Changing multi-tenant columns (`UserId` adds, removes, or behavior changes)
- Renaming a column or table
- Changing enum-to-string conversions
- Adjusting relationship cascade behavior

**Don't use for:**
- Pure code changes that don't touch the schema
- Data-only changes (use a one-off SQL script in `deployment/`, not an EF migration)

## Step 0: Classify the change

Before touching code, classify. This determines the workflow:

| Class | Example | Risk | Workflow |
|---|---|---|---|
| **Additive nullable** | Add `string? Notes` | Low | One migration |
| **Additive non-nullable** | Add `DateTime ExpiresAt` (required) | Medium | Migration + default value |
| **Multi-tenant column** | Add `UserId` to a non-tenant entity | High | Migration + filter update + regression test |
| **Rename** | `Transaction.Amount` → `Transaction.Value` | High | 3 migrations: add new, copy, drop old |
| **Destructive** | Drop column, change type with loss | Very high | Feature flag the code path, ship migration, remove flag in follow-up |
| **Index only** | Add index on `Transaction.Date` | Low | One migration |

If you're in the **High** or **Very high** rows, **stop and ask the user to confirm scope**. Don't auto-decide on a 3-migration plan.

## Step 1: Read before you write

Open and read in full:

- `src/Infrastructure.Data/Context/AppDbContext.cs` — current `OnModelCreating`, `ConfigureConventions`, `DbSet<>` declarations
- `src/Infrastructure.Data/Migrations/` — every existing migration, at least skim
- `src/Domain/Entities/v1/` — the entity you're changing
- The DataSource that owns the entity (`src/Infrastructure.Data/Postgres/{Entity}DataSource.cs`)

For multi-tenant changes, also read:

- `IUserContext` and its implementation
- Any existing test that asserts cross-user isolation (search for `IgnoreQueryFilters` in tests — these are the ones that will break)

## Step 2: Update the entity

```csharp
// src/Domain/Entities/v1/Foo.cs
public sealed record Foo
{
    [Key]
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public DateOnly CreatedOn { get; set; }   // new
    // ...
}
```

If adding a column:
- Nullable types for optional columns
- `required` modifier (C# 11+) for mandatory strings
- `default!` for required non-nullable reference types if the DB default will fill it

## Step 3: Update OnModelCreating (only if needed)

You only need to touch `OnModelCreating` for:

- New relationships (`.HasMany(...)`, `.HasOne(...)`)
- Index definitions (`.HasIndex(...)`)
- Default values that aren't EF conventions (`HasDefaultValueSql("GETDATE()")`)
- Multi-tenant query filters (see step 3.1)
- Cascade behavior changes
- Enum-to-string conversions

For a "just add a column" change, you usually don't touch `OnModelCreating`.

### 3.1 Multi-tenant filter changes (CRITICAL)

If the entity has a `UserId` and you're changing anything about it:

```csharp
// In OnModelCreating:
modelBuilder.Entity<Foo>()
    .HasQueryFilter(f => f.UserId.Equals(_userContext.UserId));
```

**Verify:**
- Existing tests that use `IgnoreQueryFilters()` still work — if they relied on a different shape, update them
- New column must be `NOT NULL` in the migration (otherwise the filter expression breaks on null rows)
- Migration default value must produce a non-null `UserId` (often the FK backfill in step 4)

If you're adding `UserId` to an entity that didn't have one before, this is a **breaking change** for any existing rows — see step 7.

## Step 4: Generate the migration

```bash
cd src/Infrastructure.Data
dotnet ef migrations add <DescriptiveName> \
  --project Wallet.Organization.Infrastructure.Data.csproj \
  --startup-project ../Api/Wallet.Organization.Api.csproj
```

**Naming:** `AddFooEntity`, `AddExpiresAtToTransaction`, `RenameAmountToValue`, `AddUserIdToFoo`. PascalCase, verb-led, no dates, no "v2"/"final".

**Don't:** don't write the migration manually. Let EF generate it, then inspect.

## Step 5: Inspect and fix the generated migration

Open the generated file. Check:

- [ ] **Both `Up` and `Down` exist** — required, always
- [ ] **Non-nullable columns have a default value** — `defaultValue: ""` or `defaultValue: 0L` or `defaultValueSql: "GETDATE()"`
- [ ] **Indexes are correct** — wrong index = slow queries forever
- [ ] **Foreign keys** — verify `onDelete` behavior matches the EF model
- [ ] **No data-loss operations** sneak in (EF rarely generates these but check)
- [ ] **Column types match conventions** — `text` vs `varchar(n)`, `timestamp with time zone` for `DateTime`

If something is wrong, **edit this migration now** — it's still local. Once committed and merged, you can never edit it again.

**Anti-pattern:** generating a migration, then realizing you forgot a column, deleting it, regenerating. If the migration is uncommitted, regenerate cleanly. If committed, leave it and add another.

## Step 6: Test the migration

Against the test DB (testcontainer Postgres if the project uses it; otherwise the dev DB):

```bash
# Apply migration
cd src/Infrastructure.Data
dotnet ef database update \
  --project Wallet.Organization.Infrastructure.Data.csproj \
  --startup-project ../Api/Wallet.Organization.Api.csproj

# Snapshot the resulting schema
dotnet ef migrations script --idempotent \
  --project Wallet.Organization.Infrastructure.Data.csproj \
  --startup-project ../Api/Wallet.Organization.Api.csproj \
  -o /tmp/schema-snapshot.sql

# Inspect: are all tables, columns, indexes, FKs what you expected?
```

If the snapshot surprises you, **fix the migration and re-test** before continuing.

**Revert the local DB to the pre-migration state** (so the next dev doesn't see your half-applied migration):

```bash
dotnet ef database update <PreviousMigrationName> \
  --project Wallet.Organization.Infrastructure.Data.csproj \
  --startup-project ../Api/Wallet.Organization.Api.csproj
```

## Step 7: For breaking changes (rename, type change, drop)

Use the **3-migration pattern**:

1. **Migration A — additive:** add the new column with nullable + default. Update the EF model to have both old and new. Ship code that reads from new, falls back to old.
2. **Migration B — backfill (data migration):** `migrationBuilder.Sql("UPDATE Foo SET NewCol = OldCol WHERE NewCol IS NULL")`. Ship code that writes to both.
3. **Migration C — destructive:** drop the old column, set new column to non-nullable. Ship code that only uses new.

In between each migration, deploy + verify. Never bundle all three into one PR.

**Feature flags:** for app-level renames, use a configuration flag so you can switch behavior without redeploying:

```csharp
if (appSettings.Features.UseNewColumn)
    query = query.Select(f => f.NewColumn);
else
    query = query.Select(f => f.OldColumn);
```

Remove the flag in the follow-up PR after migration C ships and stabilizes.

## Step 8: Multi-tenant regression test (if applicable)

If you touched a multi-tenant column or filter, add a test that asserts:

```csharp
[Fact]
public async Task Search_AsUserA_DoesNotReturnUserB_Foo()
{
    // Arrange: seed Foo for user A and user B
    // Act: search as user A
    // Assert: only user A's Foo is returned
}
```

Place it next to the entity's existing tests (search for `IgnoreQueryFilters` to find them).

## Step 9: Verify

```bash
dotnet build src/Wallet.Organization.Api.sln
dotnet test src/Tests/Wallet.Organization.Tests.csproj --no-build
dotnet csharpier --check .
```

All three must exit 0.

## Step 10: Commit

```bash
git add src/Infrastructure.Data/Migrations/<NewMigration>.cs
git add src/Infrastructure.Data/Context/AppDbContext.cs            # if changed
git add src/Domain/Entities/v1/<Entity>.cs                          # if changed
git add src/Domain/Interfaces/v1/I<Entity>DataSource.cs             # if interface changed
git add src/Infrastructure.Data/Postgres/<Entity>DataSource.cs      # if signatures changed
git add src/Tests/...                                               # new tests
git commit -m "Add <Column> to <Entity> (migration)"
```

**Never** `git add .` — sweep catches the snapshot file from step 6, which should NOT be committed.

## Common mistakes

| Mistake | Fix |
|---|---|
| Edit an already-applied migration | Add a new migration instead. Append-only. |
| Add non-nullable column without default | EF will refuse, or worse, succeed with empty default and break prod |
| Forget to update OnModelCreating for a new relationship | FK will be created but EF won't know about it on insert |
| Add UserId without query filter | Cross-tenant data leak — critical |
| Bundle 3 migrations into one PR | Use the 3-migration pattern with deploys between |
| Commit `appsettings.Development.json` with prod connection string | Use env vars or User Secrets in dev |
| Forget to revert the local DB after testing | Other devs will pull and see applied migrations they didn't run |
| Don't snapshot the schema | Apply surprise in prod; spend an afternoon debugging |
| Use `dotnet ef database update` in CI/prod | Use `dotnet ef migrations script --idempotent` and apply with a controlled tool (Flyway, dbup, psql) |

## When in doubt

- **Multi-tenant anything:** stop and ask the user. Cross-tenant data leaks are catastrophic.
- **Destructive change:** stop and ask. Get explicit sign-off.
- **Performance-affecting index missing:** add it, but mention in the commit body that prod should ANALYZE.
- **Don't know the right migration name:** use `git log --oneline src/Infrastructure.Data/Migrations/` for inspiration on past patterns.
