# Context

## Current Work Focus

Homework 06: ensuring **shared persistence interoperability** between `ConsoleApp` and `WebApp`:
- Single SQLite database file + schema (DAL migrations only)
- Shared JSON save/load format via DAL repositories (no duplicated serialization logic)
- Identical path resolution across entrypoints to prevent accidental second DB creation

## Recent Changes

- Unified SQLite path resolution for `ConsoleApp` and `WebApp` via shared DAL helper:
  - [`DAL.FileSystemHelpers.GetSqliteDbPath()`](DAL/FileSystemHelpers.cs:18)
  - [`DAL.FileSystemHelpers.GetSqliteConnectionString()`](DAL/FileSystemHelpers.cs:26)
- Updated console EF startup to use the shared connection string via [`ConsoleApp.HelperFunctions.DbContextFactory.CreateDbContext()`](ConsoleApp/HelperFunctions/DbContext.cs:8).
- Updated web EF startup to use the shared connection string via [`WebApp.Program`](WebApp/Program.cs:1) (removed runtime dependency on `Persistence:SqliteConnectionString`).
- Updated EF design-time factory to use the same shared connection string via [`DAL.AppDbContextFactory.CreateDbContext()`](DAL/AppDbContextFactory.cs:8) to avoid accidental `WebApp/app.db` creation.
- Removed `WebApp/app.db` from the repo and removed `SqliteConnectionString` from `WebApp/appsettings.json`.
- Centralized JSON serializer options inside DAL JSON repositories to ensure consistent format across entrypoints:
  - [`DAL.GameRepositoryJson`](DAL/GameRepositoryJson.cs:1)
  - [`DAL.ConfigRepositoryJson`](DAL/ConfigRepositoryJson.cs:1)

## Next Steps

- Perform a manual interoperability smoke test:
  - Console: start game → save
  - Web: `/Games/Resume` shows it → play and save
  - Console: resume same game → state matches
- UX polish (board styling, clearer winner/draw messaging).
- Implement a real `/History` page listing finished games from persistence (current placeholder).