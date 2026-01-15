# Context

## Current Work Focus

Implementing Homework 06 web application features: Razor Pages game lifecycle under `/Games/*`, stateless per-request gameplay driven by persisted `GameState`, and robust persistence switching + optimistic concurrency.

## Recent Changes

- Added `WebApp` Razor Pages project and wired it to shared `BLL`/`DAL` (no duplicated game rules, no static game state).
- Implemented canonical game pages:
  - `/Games/New` create game with persisted player types.
  - `/Games/Resume` list/delete games (PRG).
  - `/Games/Play/{gameId}` play/view game with PRG, bounds checks, and finished-game move disabling.
- Implemented persistence provider switching via config in WebApp using `Persistence:Provider = EF|JSON`.
- Ensured at least one default configuration exists in WebApp startup (bootstraps `BLL.DefaultGameConfigs.Classic` into repository, EF/JSON).
- Added configuration UI for WebApp:
  - `/Configs` list + delete configurations.
  - `/Configs/New` create new board configuration.
- Updated WebApp home page to match console menu options (start, config, resume, history, configurations, how-to).
- Accessibility/UX: improved color contrast (AA-friendly) on light pages and ensured `/Games/Play` dark theme never renders light text on a light background.

## Next Steps

- UX polish (board styling, clearer winner/draw messaging).
- Implement a real `/History` page listing finished games from persistence (current placeholder).