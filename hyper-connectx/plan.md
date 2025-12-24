# Hyper-ConnectX Implementation Plan

## Project Understanding

Hyper-ConnectX is an educational C# project implementing a generalized Connect X game (extending Connect Four) with a clean layered architecture. It supports configurable board dimensions, win conditions, and player types, featuring dual persistence (JSON/EF SQLite) and a console menu system. The groundwork (HW01-04) establishes reusable libraries for UI, business logic, and data access. HW05 adds AI opponents via Minimax with alpha-beta pruning, while HW06 extends to an ASP.NET Core Razor Pages web application supporting unlimited parallel games/users by reusing existing BLL/DAL logic.

## Step-by-Step Implementation Plan

### Overall Architecture Analysis
The existing layered architecture (Presentation → Business Logic → Data Access) is well-suited for extension. Key components:
- **BLL/GameBrain**: Core game state management, move validation, win detection.
- **DAL/IRepository**: Abstracts persistence, enabling seamless JSON/EF switching.
- **ConsoleApp/GameController**: Handles game flow, currently human-only input.

**Design Decisions**:
- Keep AI logic in BLL for UI-agnostic reusability.
- Introduce IPlayer abstraction for Human/AI players.
- For web: Use sessions for user state, DB for game persistence; turn-based gameplay via POST requests.
- Concurrency: Leverage EF/SQLite for multi-user support; no real-time required per requirements.

**Risks & Hotspots**:
- AI performance on large boards (e.g., 10x10) may require depth limiting or iterative deepening.
- Web concurrency: Ensure thread-safe game state handling; test with simulated load.
- Integration: Maintain SOLID principles; avoid UI leakage into BLL.

### Homework 05: Console AI Extension
1. **Extend Domain Models**: Add Player1Type/Player2Type (EPlayerType) to GameConfiguration.
2. **Implement Player Abstraction**: Create IPlayer interface in BLL with GetMove(GameBrain) method.
3. **HumanPlayer**: Simple implementation prompting for input.
4. **AiPlayer**: Implement Minimax with alpha-beta pruning, evaluating board states via win/draw/loss heuristics.
5. **Update GameController**: Check current player type; delegate move selection to appropriate IPlayer.
6. **Menu Integration**: Modify game creation menus to select player types for each player.
7. **Testing**: Validate all modes (H2H, H2AI, AI2AI) with various configurations.

### Homework 06: Web Application
1. **Project Setup**: Create ASP.NET Core Razor Pages project referencing BLL, DAL, MenuSystem, ConsoleUi.
2. **UI Design**: Pages for lobby (create/join games), game board display, move input.
3. **State Management**: Use ASP.NET sessions for user context; persist games via DAL.
4. **Game Logic Adaptation**: Refactor GameController into web-compatible service; handle moves via form posts.
5. **Multiplayer Support**: Games have statuses (Waiting, InProgress); users can join waiting games.
6. **Persistence**: Reuse existing repositories for save/load; support game resumption.
7. **Scalability**: Optimize DB queries; use async operations for concurrency.

### Integration Points & Abstractions
- **IPlayer**: Abstracts move selection, enabling AI/Human polymorphism.
- **GameService**: Web-specific service wrapping GameController logic for HTTP requests.
- **Responsibilities**: BLL (game rules/AI), DAL (persistence), UI layers (interaction).

### Mermaid Diagram: Web Application Architecture
```mermaid
graph TD
    A[WebApp ASP.NET Core] --> B[BLL]
    A --> C[DAL]
    A --> D[MenuSystem]
    A --> E[ConsoleUi]
    B --> F[GameBrain]
    B --> G[IPlayer: HumanPlayer/AiPlayer]
    C --> H[IRepository: EF/JSON]
    I[Razor Pages] --> J[Session Management]
    I --> K[Game State Persistence]
    L[Users] --> M[Create/Join Games]
    M --> N[Parallel Game Instances]
```

## Todo List
- [ ] Analyze existing codebase and architecture
- [ ] Extend GameConfiguration to include player types (Human/AI)
- [ ] Implement IPlayer interface in BLL for abstraction
- [ ] Create HumanPlayer implementation
- [ ] Implement AiPlayer with Minimax algorithm and alpha-beta pruning
- [ ] Integrate AI into GameController for console app
- [ ] Update console menu system to support player type selection
- [ ] Test all gameplay modes (H2H, H2AI, AI2AI) in console
- [ ] Create new ASP.NET Core Razor Pages project (WebApp)
- [ ] Configure project references to BLL, DAL, MenuSystem, ConsoleUi
- [ ] Design web UI pages (Home, CreateGame, PlayGame, etc.)
- [ ] Implement game state management using sessions and DB
- [ ] Adapt GameController logic for web requests (turn-based)
- [ ] Add support for parallel games and user sessions
- [ ] Implement all gameplay modes in web interface
- [ ] Add game persistence and resumption in web
- [ ] Test web application scalability and concurrency
- [ ] Update documentation and memory bank
- [ ] Final integration testing across console and web