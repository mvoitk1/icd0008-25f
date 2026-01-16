using BLL;
using DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace DAL;

public class GameRepositoryEF : IRepository<GameState, GameSummary>
{
    private readonly AppDbContext _dbContext;

    public GameRepositoryEF(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    public override List<(string id, GameSummary)> List()
    {
        // Deterministic order to match JSON repository behavior.
        return _dbContext.Games
            .Include(g => g.GameStatus)
            .AsEnumerable()
            .Select(g =>
            (
                id: g.Id.ToString(),
                summary: new GameSummary
                {
                    Id = g.Id.ToString(),
                    Name = g.Name,
                    Player1 = g.Player1Name,
                    Player2 = g.Player2Name,
                    SavedAt = g.SavedAt,
                    Status = g.GameStatus.Name == "InProgress"
                        ? GameStatus.InProgress
                        : GameStatus.Finished
                }
            ))
            .OrderByDescending(x => x.summary.SavedAt)
            .ThenBy(x => x.id, StringComparer.OrdinalIgnoreCase)
            .Select(x => (x.id, x.summary))
            .ToList();
    }

    public override string Save(GameState state)
    {
        var gameId = Guid.Parse(state.Id);

        if (string.IsNullOrWhiteSpace(state.ConfigurationId))
        {
            throw new InvalidOperationException("GameState.ConfigurationId is required for Save().");
        }

        var configId = Guid.Parse(state.ConfigurationId);

        // Find or create status
        var statusName = state.Status.ToString();
        var status = _dbContext.GameStatuses.FirstOrDefault(s => s.Name == statusName);
        if (status == null)
        {
            status = new GameStatusEntity { Name = statusName };
            _dbContext.GameStatuses.Add(status);
            _dbContext.SaveChanges();
        }

        var existingGame = _dbContext.Games
            .FirstOrDefault(g => g.Id == gameId);

        if (existingGame == null)
        {
            // NEW GAME
            existingGame = new GameEntity
            {
                Id = gameId,
                Name = state.Name,
                Player1Name = state.Player1Name,
                Player2Name = state.Player2Name,
                NextMoveByBlue = state.NextMoveByBlue,
                Player1Type = state.Player1Type,
                Player2Type = state.Player2Type,
                GameMode = state.GameMode,

                // Optimistic concurrency token ("rowversion" emulation).
                // Keep nullable end-to-end; EF/SQLite will set a value on updates.
                Version = null,

                SavedAt = DateTime.UtcNow,
                GameStatusId = status.Id,
                ConfigurationId = configId
            };

            int moveNum = 1;
            foreach (var m in state.Moves)
            {
                existingGame.Moves.Add(new MoveEntity
                {
                    Id = Guid.NewGuid(),
                    MoveNumber = moveNum++,
                    Column = m.Column,
                    Row = 0,
                    IsBlue = m.ByBlue,
                    ClientMoveId = m.ClientMoveId == Guid.Empty ? Guid.NewGuid() : m.ClientMoveId,
                    Timestamp = DateTime.UtcNow,
                    GameId = existingGame.Id
                });
            }
            _dbContext.Games.Add(existingGame);

#if DEBUG
            // DEBUG: validate which SQLite file is being used + concurrency token value on INSERT
            Console.WriteLine($"[GameRepositoryEF] SQLite DataSource: '{_dbContext.Database.GetDbConnection().DataSource}'");
            Console.WriteLine(
                $"[GameRepositoryEF] Inserting game {existingGame.Id}: Version is " +
                $"{(existingGame.Version == null ? "NULL" : $"len={existingGame.Version.Length}")}");
#endif

            _dbContext.SaveChanges();

            // Expose fresh concurrency token to caller (may be null on first insert)
            state.ConcurrencyToken = existingGame.Version is null
                ? null
                : Convert.ToBase64String(existingGame.Version);

            return existingGame.Id.ToString();
        }

        // UPDATE (optimistic concurrency)
        // IMPORTANT: Base64("") is a valid token for an empty rowversion (SQLite defaultValue: new byte[0]).
        // Using IsNullOrWhiteSpace() skips setting OriginalValue, which can make EF use NULL as the original
        // and produce: WHERE Version = NULL (updates 0 rows => DbUpdateConcurrencyException).
        if (state.ConcurrencyToken is not null)
        {
            var original = state.ConcurrencyToken.Length == 0
                ? Array.Empty<byte>()
                : Convert.FromBase64String(state.ConcurrencyToken);

            _dbContext.Entry(existingGame).Property(e => e.Version).OriginalValue = original;
        }

        existingGame.Name = state.Name;
        existingGame.Player1Name = state.Player1Name;
        existingGame.Player2Name = state.Player2Name;
        existingGame.NextMoveByBlue = state.NextMoveByBlue;
        existingGame.Player1Type = state.Player1Type;
        existingGame.Player2Type = state.Player2Type;
        existingGame.GameMode = state.GameMode;
        existingGame.SavedAt = DateTime.UtcNow;
        existingGame.GameStatusId = status.Id;
        existingGame.ConfigurationId = configId;

        // Idempotent + append-only move persistence:
        // - State.Moves is authoritative in-memory, but only INSERT the delta (new moves).
        // - If the caller retries the same move with same ClientMoveId, the unique index prevents duplicates.
        var existingMoveCount = _dbContext.Moves.Count(m => m.GameId == existingGame.Id);

        if (state.Moves.Count < existingMoveCount)
        {
            throw new InvalidOperationException("Cannot save: in-memory move count is behind persisted move count.");
        }

        for (var i = existingMoveCount; i < state.Moves.Count; i++)
        {
            var m = state.Moves[i];
            var clientMoveId = m.ClientMoveId == Guid.Empty ? Guid.NewGuid() : m.ClientMoveId;

            _dbContext.Moves.Add(new MoveEntity
            {
                Id = Guid.NewGuid(),
                GameId = existingGame.Id,
                MoveNumber = i + 1,
                Column = m.Column,
                Row = 0,
                IsBlue = m.ByBlue,
                ClientMoveId = clientMoveId,
                Timestamp = DateTime.UtcNow
            });
        }

        try
        {
            _dbContext.SaveChanges();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Let WebApp handle optimistic concurrency as a conflict banner + redirect.
            throw;
        }

        // IMPORTANT: After SaveChanges, the context still holds the pre-update entity version.
        // Reload the game entity in THIS context to get the new Version value.
        _dbContext.Entry(existingGame).Reload();
        state.ConcurrencyToken = existingGame.Version is null
            ? null
            : Convert.ToBase64String(existingGame.Version);

        return existingGame.Id.ToString();
    }


    public override GameState Load(string id)
    {
        var guid = Guid.Parse(id);

        var entity = _dbContext.Games
            .Include(g => g.Moves)
            .Include(g => g.GameStatus)
            .Include(g => g.Configuration)
            .FirstOrDefault(g => g.Id == guid);

        if (entity == null)
            throw new KeyNotFoundException($"Game with ID {id} not found!");

        var state = new GameState
        {
            Id = entity.Id.ToString(),
            Name = entity.Name,
            SavedAt = entity.SavedAt,
            Player1Name = entity.Player1Name,
            Player2Name = entity.Player2Name,
            NextMoveByBlue = entity.NextMoveByBlue,
            Player1Type = entity.Player1Type,
            Player2Type = entity.Player2Type,
            GameMode = entity.GameMode,
            ConcurrencyToken = entity.Version is null
                ? null
                : Convert.ToBase64String(entity.Version),

            BoardWidth = entity.Configuration.BoardWidth,
            BoardHeight = entity.Configuration.BoardHeight,
            WinCondition = entity.Configuration.WinCondition,
            WrapAround = entity.Configuration.WrapAround,
            ConfigurationId = entity.ConfigurationId.ToString(),

            Status = entity.GameStatus.Name == "InProgress"
                ? GameStatus.InProgress
                : GameStatus.Finished,

            Moves = entity.Moves
                .OrderBy(m => m.MoveNumber)
                .Select(m => new GameMove
                {
                    Column = m.Column,
                    ByBlue = m.IsBlue,
                    ClientMoveId = m.ClientMoveId
                })
                .ToList()
        };

        // Projection for legacy callers; Web should treat Moves as authoritative and can re-project too.
        var board = new int[state.BoardHeight][];
        for (int y = 0; y < state.BoardHeight; y++)
        {
            board[y] = new int[state.BoardWidth];
        }

        foreach (var move in state.Moves)
        {
            int col = move.Column;
            int piece = move.ByBlue ? 1 : 2;

            for (int row = 0; row < state.BoardHeight; row++)
            {
                if (board[row][col] == 0)
                {
                    board[row][col] = piece;
                    break;
                }
            }
        }

        state.Board = board;

        return state;
    }


    public override void Delete(string id)
    {
        var guid = Guid.Parse(id);
 
        var game = _dbContext.Games
            .Include(g => g.Moves)
            .Include(g => g.Tokens)
            .FirstOrDefault(g => g.Id == guid);
 
        if (game == null) return;
 
        // FK delete behaviors are Restrict, so delete children explicitly.
        _dbContext.Moves.RemoveRange(game.Moves);
        _dbContext.GameTokens.RemoveRange(game.Tokens);
        _dbContext.Games.Remove(game);
        _dbContext.SaveChanges();
    }
}