# Hyper-ConnectX

**Hyper-ConnectX** is a console-based implementation of the Connect X game (a generalized version of Connect Four) with configurable rules, built using a layered architecture. Its main objective is to provide an extensible and reusable game framework for educational purposes, allowing users to customize board dimensions, win conditions, and player types while supporting game persistence and resumption.

## Core Features

- Configurable game settings
    - Board size
    - Number of pieces required to connect
    - Player configurations (human / AI)
- Multiple game modes
    - Human vs Human
    - Human vs AI
    - AI vs AI
- Game state persistence
    - Saving and loading games via SQLite database
    - JSON-based configuration and state storage
- Console-based menu system for game creation, loading, and management
- Modular, layered architecture
    - Separation of UI, business logic, and data access layers
    - Reusable game logic through class libraries

## Technologies

- **C# / .NET**
- **Entity Framework Core**
- **SQLite** for persistent storage
- **JSON** for configuration and game state serialization

## Project Significance

The project demonstrates:
- Clean and layered architecture principles
- Robust game logic implementation for a generalized Connect X rule set
- Data persistence patterns using both relational databases and file-based storage
- Reusable domain logic suitable for both console and web applications

Hyper-ConnectX serves as a strong foundation for learning software development best practices in a .NET environment.

---

## Completed Groundwork (Homework 01–04)

The foundation of Hyper-ConnectX was built incrementally through earlier console-based assignments:

- **Homework 01:**  
  Implemented a reusable, class-library-based console menu system with unlimited depth, input validation, dynamic labels, hotkey management, and optional cursor-based navigation. Nullable reference warnings were elevated to errors at the solution level.

- **Homework 02:**  
  Added game configuration UI, animated console-based board rendering, and a basic game brain supporting human-to-human gameplay using configurable rules.

- **Homework 03:**  
  Implemented full CRUD support for game state and configurations using JSON file persistence.

- **Homework 04:**  
  Extended persistence with Entity Framework and SQLite using an interface-based repository pattern, allowing seamless switching between file-based and database-backed storage.

These completed components establish the architectural foundation that enables advanced AI integration (Homework 05) and scalable web-based multiplayer support (Homework 06).

---

## Upcoming Work & Milestones

### Homework 05 – Console AI Extension
**Deadline:** `2025-MM-DD 23:59:59`

Planned enhancements to the console application include:

- Implementing a **full AI opponent** using the **Minimax algorithm with alpha-beta pruning**
- Supporting all gameplay combinations:
    - Human vs Human (H2H)
    - Human vs AI (H2AI)
    - AI vs AI (AI2AI)
- Ensuring AI logic is fully integrated into the existing game brain and respects configurable rules (board size, win condition)

---

### Homework 06 – Web Application
**Deadline:** `2025-MM-DD 23:59:59`

Expansion of Hyper-ConnectX into a web-based application:

- Implement **Connect Four** as an **ASP.NET Core web application** using **Razor Pages**
- Support an **unlimited number of parallel games and users**
- Reuse all existing logic from the console version via **class libraries**, including:
    - Game brain
    - CRUD operations for game state
    - JSON and database-based persistence
- Enable all gameplay modes:
    - Human vs Human
    - Human vs AI
    - AI vs AI

#### Multiplayer Requirements

The web application must support true parallelism:

- Thousands of users can simultaneously:
    - Start new games
    - Join existing games
    - Save and resume games
- Thousands of games can run concurrently without interference
- Each game maintains its own independent state and persistence lifecycle
