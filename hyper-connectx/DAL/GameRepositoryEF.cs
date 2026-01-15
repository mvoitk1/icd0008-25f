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
        return _dbContext.Games
            .Include(g => g.GameStatus)
            .AsEnumerable()
            .Select(g =>
            (
                g.Id.ToString(),
                new GameSummary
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
            .Include(g => g.Moves)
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
                    Timestamp = DateTime.UtcNow,
                    GameId = existingGame.Id
                });
            }

            _dbContext.Games.Add(existingGame);

            _dbContext.SaveChanges();

            // Expose fresh concurrency token to caller
            state.ConcurrencyToken = Convert.ToBase64String(existingGame.Version);

            return existingGame.Id.ToString();
        }

        // UPDATE (optimistic concurrency)
        if (!string.IsNullOrWhiteSpace(state.ConcurrencyToken))
        {
            var original = Convert.FromBase64String(state.ConcurrencyToken);
            _dbContext.Entry(existingGame).Property(e => e.Version).OriginalValue = original;
        }

        existingGame.Name = state.Name;
        existingGame.Player1Name = state.Player1Name;
        existingGame.Player2Name = state.Player2Name;
        existingGame.NextMoveByBlue = state.NextMoveByBlue;
        existingGame.Player1Type = state.Player1Type;
        existingGame.Player2Type = state.Player2Type;
        existingGame.SavedAt = DateTime.UtcNow;
        existingGame.GameStatusId = status.Id;
        existingGame.ConfigurationId = configId;

        // Replace moves deterministically
        _dbContext.Moves.RemoveRange(existingGame.Moves);
        existingGame.Moves.Clear();

        int moveNumber = 1;
        foreach (var m in state.Moves)
        {
            existingGame.Moves.Add(new MoveEntity
            {
                Id = Guid.NewGuid(),
                MoveNumber = moveNumber++,
                Column = m.Column,
                Row = 0,
                IsBlue = m.ByBlue,
                Timestamp = DateTime.UtcNow,
                GameId = existingGame.Id
            });
        }

        try
        {
            _dbContext.SaveChanges();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException("Concurrency conflict: game state was updated by another request.", ex);
        }

        state.ConcurrencyToken = Convert.ToBase64String(existingGame.Version);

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
            ConcurrencyToken = Convert.ToBase64String(entity.Version),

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
                    ByBlue = m.IsBlue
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
            .FirstOrDefault(g => g.Id == guid);

        if (game == null) return;

        _dbContext.Moves.RemoveRange(game.Moves);
        _dbContext.Games.Remove(game);
        _dbContext.SaveChanges();
    }
}