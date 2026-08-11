# CLAUDE.md — `src/CrossCutting.Exceptions`

Owns the `Result<T>` pattern and the localized error catalog. Referenced by every other project, so it depends on none of them. See the repo root `CLAUDE.md` for stack, commands, and cross-cutting rules.

## `Result<T>` / `Result`

`ResultBase` holds `Errors`, `Warnings`, and `IsSuccess => Errors.Count == 0` — **success is defined as "no errors"**, and warnings ride along on success. `Result<T>` adds `Data` plus:

- `Result<T>.Success(data, warnings?)` / `Result<T>.Failure(errors, warnings?)` / `Result<T>.Failure(error)`
- `Match(onSuccess, onFailure)` — used by `BaseController` to branch into the HTTP response
- `Bind(next)` — chains a follow-up that itself returns a `Result<TNext>`, short-circuiting on failure

Constructors are private; always go through the static factories. `Failure` throws `ArgumentException` if given an empty error list. The non-generic `Result` mirrors this for void operations.

Two consumers depend on details here, so change them carefully:

- `Api/Infrastructure/ValidatorBehavior` **reflectively** invokes `Result<T>.Failure(List<Error>)` — renaming or changing that overload's signature breaks validation at runtime, not compile time.
- `BaseController.SendResultAsync` reads `result.Errors[0].Code` to pick the HTTP status.

## `Error` and `Warning`

`Error` is a `readonly record struct (string Code, string Message)` with named factories: `InternalServerError()`, `NotFound()`, `BadRequest()`, `Unauthorized()`, `Forbidden()`, `Conflict()`, and `Custom(code)`.

**The `Code` is what picks the HTTP status**, via `BaseController.ToStatusCode`, which switches on `ErrorType` enum names (in `Domain/Enum`). Nothing in these factories enforces that: their default codes are `ErrorCatalog` keys (`Error.Conflict()` defaults to `global.error.conflict`, not `"Conflict"`), so **a factory called without an explicit code falls through to HTTP 500** — as does `Error.Custom(code)`, which sets `Code == Message == code`.

Pass both arguments by name whenever the status matters:

```csharp
Error.Conflict(
    code: nameof(ErrorType.Conflict),          // → 409
    message: ErrorCatalog.AuthEmailAlreadyExists  // → the specific text
)
```

Passing the catalog key positionally is the trap: it fills `code`, so the status collapses to 500 *and* the message falls back to the generic one. `SignUpHandler` does it correctly; the `Error.Custom(ErrorCatalog.Unauthorized)` calls in the transaction handlers are the remaining 500-instead-of-401 gap.

## The catalog — `Message` is a key, not prose

`Error.Message` and `Warning.Message` carry a **catalog key**. Text is resolved at response time by `IErrorMessageProvider.GetMessage(code)` (in `BaseController`, `ValidatorBehavior`, and the JWT `OnChallenge` handler), using the current request culture set by `UseRequestLocalization` in `Program.cs`.

- `Configuration/ErrorCatalog.cs` — the `const string` keys referenced from handlers and validators
- `Catalog/catalog.pt-br.json` and `Catalog/catalog.en-us.json` — the message text, loaded by `ErrorCatalogLoader`, embedded as content
- Default culture is `pt-BR`; supported are `pt-br` and `en-us`

**Adding an error code means three edits: a const in `ErrorCatalog`, plus an entry in *both* JSON files.** A key missing from a catalog surfaces as an untranslated code in the API response.

Never put user-facing prose in a handler or validator — pass the code.

## Exceptions

`Exceptions/DatasourceException` is the only exception type here, thrown by `DataSourceBase.ExecuteAsync` in the data layer. Exceptions are for genuinely exceptional infrastructure failure; **business outcomes travel as `Result.Failure`, never as a throw.** Anything that escapes lands in `Api/Infrastructure/GlobalExceptionHandler` as a generic 500.
