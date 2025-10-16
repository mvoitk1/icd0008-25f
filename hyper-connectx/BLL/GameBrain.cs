namespace BLL;

public class GameBrain
{
    private readonly EBoardState[,] _gameBoard;
    public GameConfiguration Config { get; }
    public string Player1Name { get; }
    public string Player2Name { get; }
    public bool NextMoveByBlue { get; private set; } = true;

    public GameBrain(GameConfiguration config, string player1Name, string player2Name)
    {
        Config = config;
        Player1Name = player1Name;
        Player2Name = player2Name;
        _gameBoard = new EBoardState[config.BoardHeight, config.BoardWidth];
    }

    public EBoardState[,] GetBoard() => _gameBoard;

    public bool MakeMove(int column)
    {
        for (int row = 0; row < Config.BoardHeight; row++)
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

    public bool CheckWin()
    {
        int h = Config.BoardHeight;
        int w = Config.BoardWidth;
        int k = Config.WinCondition;

        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var color = _gameBoard[y, x];
            if (color == EBoardState.Empty) continue;

            if (CheckDir(x, y, 1, 0, color, k)) return true; // →
            if (CheckDir(x, y, 0, 1, color, k)) return true; // ↑
            if (CheckDir(x, y, 1, 1, color, k)) return true; // ↗
            if (CheckDir(x, y, 1, -1, color, k)) return true; // ↘
        }
        return false;
    }

    private bool CheckDir(int x, int y, int dx, int dy, EBoardState color, int k)
    {
        for (int i = 1; i < k; i++)
        {
            int nx = x + dx * i, ny = y + dy * i;
            if (nx < 0 || ny < 0 || nx >= Config.BoardWidth || ny >= Config.BoardHeight)
                return false;
            if (_gameBoard[ny, nx] != color)
                return false;
        }
        return true;
    }
}
