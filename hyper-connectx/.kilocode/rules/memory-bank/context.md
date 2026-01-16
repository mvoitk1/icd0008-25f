# Context

## Current Work Focus

Homework 06: ensuring **shared persistence interoperability** between `ConsoleApp` and `WebApp`:
- Single SQLite database file + schema (DAL migrations only)
- Shared JSON save/load format via DAL repositories (no duplicated serialization logic)
- Identical path resolution across entrypoints to prevent accidental second DB creation

## Recent Changes

- Unified SQLite path resolution for `ConsoleApp` and `WebApp` via shared DAL helper:
  - [`DAL.FileSystemHelpers.GetSqliteDbPath()`](DAL/FileSystemHelpers.cs:26)
  - [`DAL.FileSystemHelpers.GetSqliteConnectionString()`](DAL/FileSystemHelpers.cs:34)
- Updated console EF startup to use the shared connection string via [`ConsoleApp.HelperFunctions.DbContextFactory.CreateDbContext()`](ConsoleApp/HelperFunctions/DbContext.cs:8).
- Updated web EF startup to use the shared connection string via [`WebApp.Program`](WebApp/Program.cs:1).
- Updated EF design-time factory to use the same shared connection string via [`DAL.AppDbContextFactory.CreateDbContext()`](DAL/AppDbContextFactory.cs:8) to avoid accidental second DB creation.
- Made JSON + EF repositories more interchangeable/behaviorally consistent:
  - JSON configs now use GUID string IDs (matching EF) and deterministic ordering via [`DAL.ConfigRepositoryJson`](DAL/ConfigRepositoryJson.cs:1).
  - Game list ordering is deterministic and aligned across backends via [`DAL.GameRepositoryJson`](DAL/GameRepositoryJson.cs:1) and [`DAL.GameRepositoryEF.List()`](DAL/GameRepositoryEF.cs:15).
- Startup wiring now selects persistence provider without touching gameplay code:
  - Console uses `HX_PERSISTENCE_PROVIDER=EF|JSON` in [`ConsoleApp.Program`](ConsoleApp/Program.cs:1).
  - Web defaults to JSON when `Persistence:Provider` is missing in [`WebApp.Program`](WebApp/Program.cs:1).

## Next Steps

- Manual interoperability smoke test:
  - JSON mode: Console save → Web resume → Web save → Console resume
  - EF mode: same flow, verifying a single shared SQLite DB file is used
- UX polish (board styling, clearer winner/draw messaging).
- Implement a real `/History` page listing finished games from persistence (current placeholder).