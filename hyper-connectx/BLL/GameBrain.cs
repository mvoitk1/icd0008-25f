namespace BLL;

public class GameBrain
{
    public string GameId { get; set; } = Guid.NewGuid().ToString();
    private readonly EBoardState[,] _gameBoard;
    public GameConfiguration GameConfiguration { get; }

    public string Player1Name { get; }
    public string Player2Name { get; }

    public EPlayerType Player1Type { get; } = EPlayerType.Human;
    public EPlayerType Player2Type { get; } = EPlayerType.Human;

    public bool NextMoveByBlue { get; set; } = true;

    // AI player instances for computer players
    private readonly IAIPlayer? _player1AI;
    private readonly IAIPlayer? _player2AI;

    public GameBrain(GameConfiguration configuration, string player1Name, string player2Name)
        : this(configuration, player1Name, player2Name, EPlayerType.Human, EPlayerType.Human)
    {
    }

    // Constructor for AI players - creates AI instances based on player types
    public GameBrain(GameConfiguration configuration, string player1Name, string player2Name,
                     EPlayerType player1Type, EPlayerType player2Type)
    {
        GameConfiguration = configuration;
        Player1Name = player1Name;
        Player2Name = player2Name;
        Player1Type = player1Type;
        Player2Type = player2Type;

        _gameBoard = new EBoardState[configuration.BoardHeight, configuration.BoardWidth];

        // Create AI players if needed
        if (player1Type == EPlayerType.Computer)
            _player1AI = new MinimaxAI(5); // Default depth of 5
        if (player2Type == EPlayerType.Computer)
            _player2AI = new MinimaxAI(5); // Default depth of 5
    }

    public GameBrain(GameState savedState)
        : this(
            new GameConfiguration
            {
                Name = savedState.Name,
                BoardWidth = savedState.BoardWidth,
                BoardHeight = savedState.BoardHeight,
                WinCondition = savedState.WinCondition,
                WrapAround = savedState.WrapAround
            },
            savedState.Player1Name,
            savedState.Player2Name,
            savedState.Player1Type,
            savedState.Player2Type)
    {
        NextMoveByBlue = savedState.NextMoveByBlue;

        for (int y = 0; y < GameConfiguration.BoardHeight; y++)
        for (int x = 0; x < GameConfiguration.BoardWidth; x++)
        {
            var val = savedState.Board[y][x];
            _gameBoard[y, x] = val switch
            {
                1 => EBoardState.Blue,
                2 => EBoardState.Red,
                _ => EBoardState.Empty
            };
        }
    }

    public EBoardState[,] GetBoard()
    {
        var gameBoardCopy = new EBoardState[GameConfiguration.BoardHeight, GameConfiguration.BoardWidth];
        Array.Copy(_gameBoard, gameBoardCopy, _gameBoard.Length);
        return gameBoardCopy;
    }

    /// <summary>
    /// Creates a deep copy of the current <see cref="GameBrain"/> suitable for AI simulation.
    /// The returned instance is disconnected from the live game state.
    /// </summary>
    public GameBrain CloneForSimulation()
    {
        var simulated = new GameBrain(GameConfiguration, Player1Name, Player2Name)
        {
            NextMoveByBlue = NextMoveByBlue,
            GameId = GameId
        };

        simulated.SetBoard(GetBoard());
        return simulated;
    }

    public bool MakeMove(int column)
    {
        // Validate/normalize column index.
        // For wrap-around (cylindrical) boards we allow any integer and wrap it into [0..width-1].
        // For normal boards we keep strict bounds.
        if (GameConfiguration.WrapAround)
        {
            var w = GameConfiguration.BoardWidth;
            if (w <= 0) return false;
            column = ((column % w) + w) % w;
        }
        else
        {
            // Validate column bounds
            if (column < 0 || column >= GameConfiguration.BoardWidth)
                return false;
        }

        for (int row = 0; row < GameConfiguration.BoardHeight; row++)
        {
            if (_gameBoard[row, column] == EBoardState.Empty)
            {
                _gameBoard[row, column] = NextMoveByBlue ? EBoardState.Blue : EBoardState.Red;
                NextMoveByBlue = !NextMoveByBlue;
                return true;
            }
        }
        return false; // veerg täis
    }

    /// <summary>
    /// Gets the best move for the current AI player.
    /// </summary>
    /// <returns>Column index for the best move, or -1 if no AI player is active</returns>
    public int GetAIMove()
    {
        var aiPlayer = GetCurrentAIPlayer();
        if (aiPlayer == null)
            return -1;

        var decision = aiPlayer.DecideMove(this);
        return decision.Column;
    }

    /// <summary>
    /// Checks if the current player is an AI
    /// </summary>
    /// <returns>True if current player is AI, false otherwise</returns>
    public bool IsCurrentPlayerAI()
    {
        return GetCurrentAIPlayer() != null;
    }

    /// <summary>
    /// Gets the AI player instance for the current turn
    /// </summary>
    /// <returns>IAIPlayer instance or null if current player is human</returns>
    private IAIPlayer? GetCurrentAIPlayer()
    {
        if (NextMoveByBlue)
            return _player1AI; // Player 1 (Blue) is AI
        else
            return _player2AI; // Player 2 (Red) is AI
    }

    public List<(int x, int y)>? CheckWin()
    {
        int h = GameConfiguration.BoardHeight;
        int w = GameConfiguration.BoardWidth;
        int k = GameConfiguration.WinCondition;

        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var color = _gameBoard[y, x];
            if (color == EBoardState.Empty) continue;

            var directions = new (int dx, int dy)[] { (1, 0), (0, 1), (1, 1), (1, -1) };

            foreach (var (dx, dy) in directions)
            {
                var winCoords = CheckDirWithCoords(x, y, dx, dy, color, k);
                if (winCoords != null)
                    return winCoords;
            }
        }
        return null;
    }

    private List<(int x, int y)>? CheckDirWithCoords(int x, int y, int dx, int dy, EBoardState color, int k)
    {
        var coords = new List<(int x, int y)> { (x, y) };

        for (int i = 1; i < k; i++)
        {
            int nx = x + dx * i;
            int ny = y + dy * i;

            if (GameConfiguration.WrapAround)
                nx = (nx + GameConfiguration.BoardWidth) % GameConfiguration.BoardWidth;
            else
            {
                // For non-wrap-around boards, check bounds before accessing
                if (nx < 0 || nx >= GameConfiguration.BoardWidth)
                    return null;
            }

            if (ny < 0 || ny >= GameConfiguration.BoardHeight)
                return null;

            if (_gameBoard[ny, nx] != color)
                return null;

            coords.Add((nx, ny));
        }

        return coords;
    }

    public void SetBoard(EBoardState[,] newBoard)
    {
        for (int y = 0; y < GameConfiguration.BoardHeight; y++)
        for (int x = 0; x < GameConfiguration.BoardWidth; x++)
        {
            _gameBoard[y, x] = newBoard[y, x];
        }
    }
    public bool IsBoardFull()
    {
        var board = GetBoard();
        int height = board.GetLength(0);
        int width = board.GetLength(1);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (board[y, x] == EBoardState.Empty)
                    return false;
            }
        }

        return true;
    }
}
