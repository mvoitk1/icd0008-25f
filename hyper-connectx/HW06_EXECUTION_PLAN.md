# HW06 – Web Application Execution Plan (Temporary)

Status: In progress

## Goal
Implement Connect4 as an ASP.NET Core Razor Pages web application.

## Core Requirements
- Razor Pages (ASP.NET Core)
- Unlimited parallel users and games
- Stateless per request
- Reuse ALL logic from:
    - BLL (GameBrain, GameState, AI)
    - DAL (EF + JSON repositories)
- Support h2h, h2ai, ai2ai
- Persistence is the source of truth

## Architectural Rules
- No static or in-memory game state
- Every request identifies a GameId
- Razor Pages are thin (UI + orchestration only)
- No logic duplication from ConsoleApp
- No SignalR, WebSockets, or background loops

## Planned Pages
- Index (main menu)
- Games/New
- Games/Play/{gameId}
- Games/List (continue)
- Games/Join/{gameId}
- Configs (CRUD)

## Request Flow (Play)
- GET: load GameState from repo, render board
- POST: apply move via GameBrain / AI, save state, redirect (PRG)

## Non-Goals
- No authentication
- No real-time updates
- No AI difficulty tuning
- No UI polish beyond basic Razor

## Implementation Order
1. WebApp project + references
2. Program.cs DI setup
3. Games/New page
4. Games/Play page (GET)
5. Games/Play move handling (POST)
6. AI turn integration
7. Games/List / Join
8. Manual concurrency sanity check
