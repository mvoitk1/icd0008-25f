using BLL;
using ConsoleUi;
using DAL;

namespace ConsoleApp;

public class GameController
{
    private readonly List<GameMove> _moves = new();
    private readonly GameBrain _gameState;
    
    private readonly IRepository<GameState, GameSummary> _repoGame;
    
    private readonly IRepository<GameConfiguration, string> _repoConfig;

    public GameController(IRepository<GameState, GameSummary> repo, IRepository<GameConfiguration, string> repoConfig)
        : this(new GameConfiguration
        {
            Name = "Classic 6x7",
            BoardWidth = 7,
            BoardHeight = 6,
            WinCondition = 4,
            WrapAround = false
        }, EPlayerType.Human, EPlayerType.Human, repo, repoConfig)
    { }

    public GameController(GameConfiguration config, EPlayerType player1Type, EPlayerType player2Type, IRepository<GameState, GameSummary> repo, IRepository<GameConfiguration, string> repoConfig)
    {
        _repoGame = repo;
        _repoConfig = repoConfig;
        
        // Get player names based on player types
        string p1Name, p2Name;
        if (player1Type == EPlayerType.Human)
        {
            Console.Write("Sisesta mängija 1 nimi (sinine): ");
            p1Name = Console.ReadLine() ?? "Player 1";
        }
        else
        {
            p1Name = "AI Player 1";
            Console.WriteLine("Mängija 1 (sinine): AI");
        }
        
        if (player2Type == EPlayerType.Human)
        {
            Console.Write("Sisesta mängija 2 nimi (punane): ");
            p2Name = Console.ReadLine() ?? "Player 2";
        }
        else
        {
            p2Name = "AI Player 2";
            Console.WriteLine("Mängija 2 (punane): AI");
        }

        _gameState = new GameBrain(config, p1Name, p2Name, player1Type, player2Type);
    }
    
    public GameController(GameConfiguration config, GameState savedState, IRepository<GameState, GameSummary> repo, IRepository<GameConfiguration, string> repoConfig)
    {
        _repoGame = repo;
        _repoConfig = repoConfig;

        _gameState = new GameBrain(
            config,
            savedState.Player1Name,
            savedState.Player2Name,
            savedState.Player1Type,
            savedState.Player2Type)
        {
            NextMoveByBlue = savedState.NextMoveByBlue,
            GameId = savedState.Id
        };

        _moves = new List<GameMove>(savedState.Moves);

        var restoredBoard = new EBoardState[config.BoardHeight, config.BoardWidth];
        for (int y = 0; y < config.BoardHeight; y++)
        for (int x = 0; x < config.BoardWidth; x++)
        {
            var value = savedState.Board[y][x];
            restoredBoard[y, x] = value switch
            {
                1 => EBoardState.Blue,
                2 => EBoardState.Red,
                _ => EBoardState.Empty
            };
        }

        _gameState.SetBoard(restoredBoard);

        Console.WriteLine($"\nJätkad mängu: {savedState.Name}");
        Thread.Sleep(1000);
    }


    public void GameLoop()
    {
        bool gameOver = false;
    
        while (!gameOver)
        {
            Console.Clear();
            Ui.DrawBoard(_gameState.GetBoard());
            
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("\n(Q) Välju mängust");
            Console.ResetColor();
            
            // Check if current player is AI
            if (_gameState.IsCurrentPlayerAI())
            {
                // AI's turn - automatically make move
                Console.WriteLine("AI mängib...");
                Thread.Sleep(1000); // Small delay for dramatic effect
                
                int aiMove = _gameState.GetAIMove();
                if (aiMove == -1)
                {
                    Console.WriteLine("AI ei suuda käiku teha!");
                    Thread.Sleep(1000);
                    continue;
                }
                
                var colIndex = aiMove;
                var currentPlayerState = _gameState.NextMoveByBlue ? EBoardState.Blue : EBoardState.Red;
    
                AnimateDrop(colIndex, currentPlayerState);
    
                bool valid = _gameState.MakeMove(colIndex);
                if (!valid) continue;
                _moves.Add(new GameMove
                {
                    Column = colIndex,
                    ByBlue = currentPlayerState == EBoardState.Blue
                });
            }
            else
            {
                // Human's turn - get input
                Console.WriteLine(_gameState.NextMoveByBlue
                    ? $"{_gameState.Player1Name} (sinine, S) vali veerg (1-{_gameState.GameConfiguration.BoardWidth}):"
                    : $"{_gameState.Player2Name} (punane, P) vali veerg (1-{_gameState.GameConfiguration.BoardWidth}):");
    
                var input = Console.ReadLine()?.Trim().ToLower();
    
                if (input == "q")
                {
                    if (AskSaveBeforeExit())
                        SaveCurrentGame();

                    Console.WriteLine("\nMäng lõpetatud.");
                    Thread.Sleep(1000);
                    gameOver = true;
                    continue;
                }
    
                if (!int.TryParse(input, out int col) || col < 1 || col > _gameState.GameConfiguration.BoardWidth)
                    continue;
    
                var colIndex = col - 1;
    
                var currentPlayerState = _gameState.NextMoveByBlue ? EBoardState.Blue : EBoardState.Red;
    
                AnimateDrop(colIndex, currentPlayerState);
    
                bool valid = _gameState.MakeMove(colIndex);
                if (!valid) continue;
                _moves.Add(new GameMove
                {
                    Column = colIndex,
                    ByBlue = currentPlayerState == EBoardState.Blue
                });
            }
    
            var winningCells = _gameState.CheckWin();
            if (winningCells != null)
            {
                Ui.AnimateWin(_gameState.GetBoard(), winningCells);
                Console.WriteLine(_gameState.NextMoveByBlue
                    ? $"{_gameState.Player2Name} (punane) võitis!"
                    : $"{_gameState.Player1Name} (sinine) võitis!");
    
                gameOver = true;
                SaveCurrentGame(finished: true);
                continue;
            }
    
            if (_gameState.IsBoardFull())
            {
                Ui.DrawBoard(_gameState.GetBoard());
                Console.WriteLine("Viik!");
                gameOver = true;
                SaveCurrentGame(finished: true);
                continue;
            }
        }
    
        Console.WriteLine("\nMäng läbi! Vajuta suvalist klahvi, et väljuda.");
        Console.ReadKey();
    }
    
    private void AnimateDrop(int col, EBoardState state)
    {
        var board = _gameState.GetBoard();
        int height = _gameState.GameConfiguration.BoardHeight;

        for (int row = height - 1; row >= 0; row--)
        {
            if (row < height - 1 && board[row + 1, col] != EBoardState.Empty)
                break;

            var tempBoard = (EBoardState[,])board.Clone();
            tempBoard[row, col] = state;

            Ui.DrawBoard(tempBoard);
            Thread.Sleep(80);
        }
    }
    
    private bool AskSaveBeforeExit()
    {
        Console.Write("\nKas soovid mängu salvestada enne väljumist? (y/n): ");
        var answer = Console.ReadLine()?.Trim().ToLower();
        return answer == "y" || answer == "yes" || answer == "j";
    }

    private void SaveCurrentGame(bool finished = false)
    {
        // ---------------------------------------------
        // 1) FIX: määrame ConfigurationId, kui see on tühi
        // ---------------------------------------------
        if (_gameState.GameConfiguration.Id == Guid.Empty)
        {
            // Proovime leida konfi DB-st nime järgi
            var allConfigs = _repoConfig?.List(); // vajadusel lisa _repoConfig repo
            if (allConfigs != null)
            {
                var existing = allConfigs.FirstOrDefault(c =>
                    c.Item2 == _gameState.GameConfiguration.Name);

                if (existing != default)
                {
                    _gameState.GameConfiguration.Id = Guid.Parse(existing.Item1);
                }
            }
        }

        // ---------------------------------------------
        // 2) Kontroll veelkord
        // ---------------------------------------------
        if (_gameState.GameConfiguration.Id == Guid.Empty)
        {
            throw new Exception("ConfigurationId is empty — cannot save game!");
        }

        // ---------------------------------------------
        // 3) Loo GameState
        // ---------------------------------------------
        var state = new GameState
        {
            Id = _gameState.GameId,
            Name = _gameState.GameConfiguration.Name,
            Player1Name = _gameState.Player1Name,
            Player2Name = _gameState.Player2Name,
            NextMoveByBlue = _gameState.NextMoveByBlue,
            Player1Type = _gameState.Player1Type,
            Player2Type = _gameState.Player2Type,
            BoardWidth = _gameState.GameConfiguration.BoardWidth,
            BoardHeight = _gameState.GameConfiguration.BoardHeight,
            WinCondition = _gameState.GameConfiguration.WinCondition,
            WrapAround = _gameState.GameConfiguration.WrapAround,
            Board = ConvertBoard(_gameState.GetBoard()),
            Moves = _moves,
            Status = finished
                ? GameStatus.Finished
                : ( _gameState.IsBoardFull() ? GameStatus.Finished : GameStatus.InProgress ),
            ConfigurationId = _gameState.GameConfiguration.Id.ToString()
        };

        _repoGame.Save(state);

        Console.WriteLine(finished
            ? "\nMäng salvestatud ajalukku!"
            : "\nMäng salvestatud!");
        Thread.Sleep(1000);
    }

    private int[][] ConvertBoard(EBoardState[,] board)
    {
        int height = board.GetLength(0);
        int width = board.GetLength(1);
        var result = new int[height][];

        for (int y = 0; y < height; y++)
        {
            result[y] = new int[width];
            for (int x = 0; x < width; x++)
                result[y][x] = (int)board[y, x];
        }

        return result;
    }

}