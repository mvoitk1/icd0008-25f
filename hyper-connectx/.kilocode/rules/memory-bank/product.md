# Product Description

## Why Hyper-ConnectX Exists

Hyper-ConnectX is an educational software project designed to demonstrate best practices in .NET development, layered architecture, and game logic implementation. It serves as a practical example for learning software engineering concepts through the development of a configurable Connect X game (generalized Connect Four).

## Problems It Solves

- **Educational Framework**: Provides a structured codebase for teaching layered architecture, dependency injection, data persistence patterns, and game AI implementation.
- **Configurable Game Logic**: Allows experimentation with different board sizes, win conditions, and game rules to understand algorithmic complexity.
- **Persistence Patterns**: Demonstrates both file-based (JSON) and database-backed (SQLite/EF Core) storage strategies.
- **Extensibility**: Offers a foundation for adding AI opponents, web interfaces, and multiplayer features.

## How It Works

The application runs as a console-based menu system where users can:
1. Start new games with predefined or custom configurations
2. Configure new game boards with variable dimensions and win conditions
3. Resume saved games from persistent storage
4. View game history and statistics
5. Manage game configurations

Games support human vs human, human vs AI, and AI vs AI modes. The core game logic handles move validation, win detection (including wrap-around boards), and state management.

## User Experience Goals

- **Intuitive Console Interface**: Clean, navigable menu system with Estonian language support
- **Robust Error Handling**: Comprehensive input validation and graceful error recovery
- **Performance**: Efficient game logic that can handle large boards and complex win conditions
- **Educational Value**: Well-documented, modular code that serves as a reference implementation
- **Scalability**: Architecture designed to support future web and multiplayer extensions