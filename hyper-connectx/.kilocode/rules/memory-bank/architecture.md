# Architecture

## System Architecture

Hyper-ConnectX follows a clean layered architecture pattern with clear separation of concerns:

- **Presentation Layer (ConsoleApp)**: Handles user interaction, menu navigation, and game flow control
- **Business Logic Layer (BLL)**: Contains core game logic, domain entities, and game rules
- **Data Access Layer (DAL)**: Manages data persistence through repository pattern with support for multiple storage backends
- **Shared Libraries**: MenuSystem (reusable menu framework), ConsoleUi (UI rendering utilities)

## Source Code Paths

- `/BLL/` - Business logic and domain models
- `/DAL/` - Data access repositories and entities
- `/ConsoleApp/` - Console application entry point and menu actions
- `/MenuSystem/` - Reusable menu framework
- `/ConsoleUi/` - Console UI rendering utilities

## Key Technical Decisions

- **Layered Architecture**: Strict separation between UI, business logic, and data access
- **Repository Pattern**: Interface-based data access allowing seamless switching between JSON and EF/SQLite storage
- **Entity Framework Core**: Chosen for relational data persistence with SQLite
- **Nullable Reference Types**: Enabled at solution level with warnings as errors for null safety
- **Class Library Structure**: Modular design allowing reuse in future web applications

## Design Patterns in Use

- **Repository Pattern**: Abstract data access through IRepository<TData, TListItem> interface
- **Factory Pattern**: AppDbContextFactory for EF context creation
- **Strategy Pattern**: Multiple repository implementations (JSON vs EF)
- **Domain Model Pattern**: Rich domain objects in BLL with encapsulated business logic

## Component Relationships

```
ConsoleApp
├── MenuSystem (reusable menu framework)
├── ConsoleUi (UI rendering)
├── BLL (game logic)
│   └── GameBrain (core game state management)
└── DAL (data persistence)
    ├── IRepository (interface)
    ├── ConfigRepositoryEF/Json
    └── GameRepositoryEF/Json
```

## Critical Implementation Paths

- **Game Initialization**: GameConfiguration → GameBrain → GameController
- **Move Execution**: User Input → GameController → GameBrain.MakeMove() → Win Check
- **Persistence**: GameState serialization/deserialization through repository interfaces
- **Menu Navigation**: MenuSystem handles all user navigation and action dispatching