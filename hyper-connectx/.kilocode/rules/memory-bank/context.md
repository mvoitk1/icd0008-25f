# Context

## Current Work Focus

Creating detailed implementation plan for Homework 05 (Console AI Extension) and Homework 06 (Web Application). The project foundation is complete with layered architecture, configurable game logic, and dual persistence (JSON + EF/SQLite). Ready to integrate AI opponent using Minimax algorithm with alpha-beta pruning and build ASP.NET Core web application.

## Recent Changes

- Completed Homework 04: Extended persistence with Entity Framework Core and SQLite using interface-based repository pattern
- Established seamless switching between file-based (JSON) and database-backed storage
- Added EF migrations and entities for games, configurations, moves, and statuses
- Updated console app to use EF repositories by default

## Next Steps

- Implement full AI opponent using Minimax algorithm with alpha-beta pruning
- Support all gameplay combinations: H2H, H2AI, AI2AI
- Ensure AI integrates with existing game brain and respects configurable rules
- Build ASP.NET Core Razor Pages web application supporting unlimited parallel games and users
- Reuse existing BLL, DAL, and other libraries in web application
- Enable all gameplay modes in web interface