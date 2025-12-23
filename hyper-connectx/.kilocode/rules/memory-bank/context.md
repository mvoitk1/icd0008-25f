# Context

## Current Work Focus

Preparing for Homework 05 - Console AI Extension. The project foundation is complete with layered architecture, configurable game logic, and dual persistence (JSON + EF/SQLite). Ready to integrate AI opponent using Minimax algorithm with alpha-beta pruning.

## Recent Changes

- Completed Homework 04: Extended persistence with Entity Framework Core and SQLite using interface-based repository pattern
- Established seamless switching between file-based (JSON) and database-backed storage
- Added EF migrations and entities for games, configurations, moves, and statuses
- Updated console app to use EF repositories by default

## Next Steps

- Implement full AI opponent using Minimax algorithm with alpha-beta pruning
- Support all gameplay combinations: H2H, H2AI, AI2AI
- Ensure AI integrates with existing game brain and respects configurable rules
- Prepare foundation for Homework 06 (Web application with ASP.NET Core Razor Pages)