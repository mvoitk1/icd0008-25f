# Tech

## Technologies Used

- **C# / .NET 9.0**: Core framework with latest language features
- **Entity Framework Core 9.0.10**: ORM for database operations
- **SQLite**: Embedded database for persistent storage
- **System.Text.Json**: For JSON serialization in file-based persistence
- **Console UI**: Text-based interface with ANSI escape codes for rendering

## Development Setup

- **IDE**: Rider or Visual Studio with .NET support
- **SDK**: .NET 9.0 SDK required
- **Database**: SQLite (automatically created via EF migrations)
- **Build System**: MSBuild with Directory.Build.props for shared configuration

## Technical Constraints

- **Console-Based**: Limited to terminal interface, no GUI
- **Single-Threaded**: Current implementation doesn't support concurrent games
- **Memory-Bound**: Game state loaded entirely in memory
- **File System Access**: Requires write permissions for JSON persistence

## Dependencies

### Core Dependencies
- Microsoft.EntityFrameworkCore (9.0.10)
- Microsoft.EntityFrameworkCore.Design (9.0.10)
- Microsoft.EntityFrameworkCore.Sqlite (9.0.10)

### Project References
- BLL (Business Logic Layer)
- DAL (Data Access Layer)
- MenuSystem (Menu Framework)
- ConsoleUi (UI Components)

## Tool Usage Patterns

- **EF Migrations**: Used for database schema management
- **Repository Pattern**: Abstracts data access for testability and flexibility
- **Factory Pattern**: For DbContext creation in different environments
- **Layered Architecture**: Strict separation of concerns across projects