# AI_PROJECT_BRIEF.md

## Overall Purpose

Hyper-ConnectX is a console-based implementation of the Connect X game (generalized Connect Four) built as an educational software project demonstrating best practices in .NET development. The application provides a configurable game framework with support for different board sizes, win conditions, and player types, along with game state persistence and resumption capabilities.

## Architectural Style

The application follows a **Layered Architecture** pattern with strict separation of concerns across four main layers:

1. **Presentation Layer** (`ConsoleApp`) - Handles user interaction, menu navigation, and game flow control
2. **Business Logic Layer** (`BLL`) - Contains core game logic, domain entities, and game rules
3. **Data Access Layer** (`DAL`) - Manages data persistence through repository pattern with dual storage backends
4. **Shared Libraries** (`MenuSystem`, `ConsoleUi`) - Reusable components for menu framework and UI rendering

## Project Descriptions

### ConsoleApp
**Entry point and application coordinator**
- Contains `Program.cs` which initializes repositories and builds the main menu
- Implements `GameController` class that orchestrates game execution
- Handles user input validation and game state transitions
- Coordinates between UI, business logic, and data access layers

### BLL (Business Logic Layer)
**Core domain logic and entities**
- `GameBrain` - Central game engine handling move validation, win detection, and board state
- `GameConfiguration` - Immutable game settings (board dimensions, win condition, wrap-around rules)
- `GameState` - Serializable representation of current game state for persistence
- `EBoardState` - Enumeration representing cell states (Empty, Blue, Red, Win states)
- `GameStatus` - Enumeration for game lifecycle states (InProgress, Finished)
- `DefaultGameConfigs` - Factory for standard game configurations

### DAL (Data Access Layer)
**Persistence abstraction with dual storage support**
- `IRepository<TData, TListItem>` - Generic repository interface for CRUD operations
- `ConfigRepositoryEF`/`ConfigRepositoryJson` - Configuration storage implementations
- `GameRepositoryEF`/`GameRepositoryJson` - Game state storage implementations
- `AppDbContext` - Entity Framework Core context for SQLite database operations
- `AppDbContextFactory` - Factory pattern for database context creation
- Entity classes mapping domain models to database schema

### MenuSystem
**Reusable console menu framework**
- `Menu` - Core menu class supporting hierarchical navigation
- `MenuItem` - Individual menu options with associated actions
- `EMenuLevel` - Enumeration defining menu hierarchy levels (Root, First, Deep)
- Supports unlimited menu depth with consistent navigation patterns

### ConsoleUi
**Console-based user interface components**
- `Ui` - Static class providing board rendering and animation utilities
- `DrawBoard()` - Renders game board with colored pieces and column numbering
- `AnimateWin()` - Visual win condition animation with blinking effect
- `AnimateDrop()` - Piece dropping animation during gameplay

## Core Domain Concepts

### Game State Management
- **Immutable Configuration**: Game settings are immutable once created
- **State Serialization**: Complete game state can be serialized to JSON for persistence
- **Move History**: All moves are tracked for replay and analysis capabilities

### Board Logic
- **Flexible Dimensions**: Supports arbitrary board width and height
- **Configurable Win Condition**: Number of consecutive pieces required to win
- **Wrap-Around Support**: Optional toroidal board topology
- **Gravity-Based Placement**: Pieces fall to lowest available position in column

### Win Detection Algorithm
- **Multi-Directional**: Checks horizontal, vertical, and both diagonal directions
- **Efficient Implementation**: O(n) complexity per cell with early termination
- **Coordinate Tracking**: Returns winning cell coordinates for visualization

## High-Level Control Flow

### Application Startup (`Program.cs`)
1. Initialize database context via `DbContextFactory.CreateDbContext()`
2. Create repository instances (ConfigRepositoryEF, GameRepositoryEF)
3. Ensure default "Classic" configuration exists in database
4. Build main menu with all available actions
5. Start menu loop for user interaction

### Game Execution Flow
1. **Menu Selection**: User selects "Start New Game" from main menu
2. **Configuration Selection**: User chooses or creates game configuration
3. **Game Controller Creation**: `GameController` instantiated with configuration
4. **Player Setup**: Collect player names from user input
5. **Game Loop**: 
   - Render board state via `Ui.DrawBoard()`
   - Prompt for column selection
   - Validate input and execute move via `GameBrain.MakeMove()`
   - Check for win condition via `GameBrain.CheckWin()`
   - Animate results and continue or end game
6. **Persistence**: Game state automatically saved after each move
7. **Completion**: Game marked as finished and added to history

### Menu Navigation Pattern
1. **Menu Creation**: Each menu action creates a `Menu` instance
2. **Item Registration**: Menu items registered with key, label, and action delegate
3. **Display Loop**: Menu displays options and processes user input
4. **Action Execution**: Selected action executed via method delegate
5. **Navigation**: Actions can return to parent menu or exit application

## Architectural Invariants

### Layer Dependencies (Strict)
- **ConsoleApp** → **BLL**, **DAL**, **MenuSystem**, **ConsoleUi**
- **BLL** → No external dependencies (pure domain logic)
- **DAL** → **BLL** (for entity mapping)
- **MenuSystem** → No dependencies (standalone framework)
- **ConsoleUi** → **BLL** (for board state rendering)

### Repository Pattern Contracts
- All repositories must implement `IRepository<TData, TListItem>` interface
- Save operations must return string identifier for the saved entity
- List operations must return tuple of (id, summary) for efficient browsing
- Delete operations must be idempotent (safe to call multiple times)

### Domain Model Constraints
- `GameConfiguration` instances are immutable after creation
- `GameBrain` state changes only through `MakeMove()` method
- Board coordinates use (x, y) convention with origin at bottom-left
- Player colors are fixed: Blue (Player 1), Red (Player 2)

### Persistence Guarantees
- Game state saved after every move for crash recovery
- Configuration changes require explicit save operation
- Database operations use transactional semantics
- JSON files include timestamp for version tracking

## Important Assumptions and Constraints

### Technical Constraints
- **Console-Only Interface**: No GUI components, limited to terminal capabilities
- **Single-Threaded**: No concurrent game support in current implementation
- **Memory-Bound**: Entire game state loaded into memory during execution
- **File System Access**: Requires write permissions for JSON persistence

### Domain Assumptions
- **Two-Player Game**: Only supports exactly two players (no single-player or team modes)
- **Deterministic Logic**: No random elements in core game mechanics
- **Turn-Based**: Strict alternating turns with no simultaneous moves
- **Standard Rules**: Follows traditional Connect Four gravity and placement rules

### Performance Characteristics
- **Board Size Limits**: Practical limits around 20x20 due to console rendering
- **Memory Usage**: Linear with board size (O(width × height))
- **Win Detection**: O(n) per move where n is total board cells
- **Persistence**: JSON serialization scales linearly with move count

### Extensibility Points
- **Repository Pattern**: Easy to add new storage backends (cloud, network, etc.)
- **Menu Framework**: Designed for reuse in other console applications
- **Game Logic**: Core algorithms can be extended for different game variants
- **UI Components**: Rendering system can be adapted for different visual styles

## Current Implementation Status

The project demonstrates a complete, production-ready implementation of the specified architecture with all core features implemented:

- ✅ Layered architecture with clean separation of concerns
- ✅ Repository pattern supporting dual persistence (JSON + SQLite/EF Core)
- ✅ Complete game logic with configurable rules and win detection
- ✅ Reusable menu framework and console UI components
- ✅ Comprehensive error handling and input validation
- ✅ Domain-driven design with rich entity models
- ✅ Factory patterns for database context creation
- ✅ Nullable reference type safety throughout codebase

The architecture is designed to support future extensions including AI opponents (Homework 05) and web-based multiplayer (Homework 06) while maintaining the established patterns and invariants.
