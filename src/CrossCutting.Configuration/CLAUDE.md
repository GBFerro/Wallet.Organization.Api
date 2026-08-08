# CLAUDE.md — `src/CrossCutting.Configuration`

Security implementations for the ports declared in `src/Domain/Interfaces/v1/Security/`. Currently just `Security/JwtService.cs` (`IJwtService`) and `Security/PasswordHasher.cs` (`IPasswordHasher`). See the repo root `CLAUDE.md` for stack, commands, and cross-cutting rules.

- Both are registered as **Singleton** in `Api/Infrastructure/Extensions/DependencyInjectionExtension.cs`. They must stay stateless and thread-safe — no Scoped dependencies (no `AppDbContext`, no `IUserContext`); take what you need as method arguments.
- Config comes from `AppSettings.JwtConfig` / `AppSettings.Security` (`Domain/Models/v1/Settings/`), bound in `Program.cs`.
- Token *validation parameters* live separately, in `AuthenticationExtensions` on the Api side (`ValidIssuer`, `ValidAudience`, `IssuerSigningKey`, `ClockSkew = TimeSpan.Zero`). If you change how tokens are **issued** here, check that file for the matching **validation** change — a mismatch fails only at runtime.
- Claims written here must match what `Api/Infrastructure/UserContext.cs` reads: `ClaimTypes.NameIdentifier` (parsed as `Guid` → `UserId`), `ClaimTypes.Email`, `ClaimTypes.Name`, `CustomClaimTypes.SessionId`, plus a role claim matching a `Role` enum name for the `Admin`/`User`/`UserOrAdmin` policies to work.
- Consumed by the auth slices in `Domain/Command/v1/` (`SignUp`, `SignIn`, `RefreshToken`).
- Never commit real signing keys — `JwtConfig.SecretKey` comes from configuration.
