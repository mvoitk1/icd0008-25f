using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Game;

public class PlayModel : PageModel
{
    private readonly IRepository<GameState, GameSummary> _gameRepository;

    public PlayModel(IRepository<GameState, GameSummary> gameRepository)
    {
        _gameRepository = gameRepository;
    }

    public GameState GameState { get; set; } = new();
    public string ErrorMessage { get; set; } = string.Empty;
    
    // Game mode properties - can be set via query string, route value, or TempData
    [BindProperty(SupportsGet = true)]
    public string? GameMode { get; set; }
    
    [BindProperty(SupportsGet = true)]
    public string? Player1Type { get; set; }
    
    [BindProperty(SupportsGet = true)]
    public string? Player2Type { get; set; }

    public IActionResult OnGet(string gameId)
    {
        // Validate gameId parameter
        if (string.IsNullOrEmpty(gameId))
        {
            ErrorMessage = "Game ID is required.";
            return Page();
        }

        try
        {
            // Load game state from repository
            GameState = _gameRepository.Load(gameId);
            
            // If game not found, set error message
            if (GameState == null || string.IsNullOrEmpty(GameState.Id))
            {
                ErrorMessage = $"Game with ID '{gameId}' not found.";
                return Page();
            }
            
            // Initialize game mode from TempData if not provided in query
            if (string.IsNullOrEmpty(GameMode) && TempData.ContainsKey("GameMode"))
            {
                GameMode = TempData["GameMode"] as string;
            }
            
            if (string.IsNullOrEmpty(Player1Type) && TempData.ContainsKey("Player1Type"))
            {
                Player1Type = TempData["Player1Type"] as string;
            }
            
            if (string.IsNullOrEmpty(Player2Type) && TempData.ContainsKey("Player2Type"))
            {
                Player2Type = TempData["Player2Type"] as string;
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error loading game: {ex.Message}";
            return Page();
        }

        return Page();
    }

    public IActionResult OnPost(string gameId, int column)
    {
        // Validate gameId parameter
        if (string.IsNullOrEmpty(gameId))
        {
            ErrorMessage = "Game ID is required.";
            return Page();
        }

        // Validate column parameter
        if (column < 0)
        {
            ErrorMessage = "Invalid column selection.";
            return Page();
        }

        try
        {
            // Load game state from repository
            var gameState = _gameRepository.Load(gameId);
            
            // If game not found, set error message
            if (gameState == null || string.IsNullOrEmpty(gameState.Id))
            {
                ErrorMessage = $"Game with ID '{gameId}' not found.";
                return Page();
            }
            
            // Get game mode from form data or TempData
            var gameMode = Request.Form["GameMode"].FirstOrDefault() ??
                          (TempData.ContainsKey("GameMode") ? TempData["GameMode"] as string : null);
            
            var player1Type = Request.Form["Player1Type"].FirstOrDefault() ??
                             (TempData.ContainsKey("Player1Type") ? TempData["Player1Type"] as string : null);
            
            var player2Type = Request.Form["Player2Type"].FirstOrDefault() ??
                             (TempData.ContainsKey("Player2Type") ? TempData["Player2Type"] as string : null);

            // Create GameBrain with AI support based on game mode
            var gameBrain = CreateGameBrain(gameState, gameMode, player1Type, player2Type);

            // Handle AI turn if current player is AI
            if (gameBrain.IsCurrentPlayerAI())
            {
                var aiColumn = gameBrain.GetAIMove();
                if (aiColumn >= 0)
                {
                    // Validate AI move is within valid column bounds
                    if (aiColumn >= 0 && aiColumn < gameState.BoardWidth)
                    {
                        column = aiColumn;
                    }
                    else
                    {
                        ErrorMessage = "AI returned invalid move. Column out of bounds.";
                        return Page();
                    }
                }
                else
                {
                    ErrorMessage = "AI failed to make a move.";
                    return Page();
                }
            }
            else if (column < 0)
            {
                ErrorMessage = "Invalid column selection.";
                return Page();
            }

            // Apply the move using GameBrain logic
            var moveSuccessful = gameBrain.MakeMove(column);

            if (!moveSuccessful)
            {
                ErrorMessage = "Invalid move. Column may be full or out of bounds.";
                return Page();
            }

            // Update game state with new board and move count
            var newBoard = gameBrain.GetBoard();
            gameState.Board = new int[newBoard.GetLength(0)][];
            for (int y = 0; y < newBoard.GetLength(0); y++)
            {
                gameState.Board[y] = new int[newBoard.GetLength(1)];
                for (int x = 0; x < newBoard.GetLength(1); x++)
                {
                    gameState.Board[y][x] = newBoard[y, x] switch
                    {
                        EBoardState.Blue => 1,
                        EBoardState.Red => 2,
                        _ => 0
                    };
                }
            }

            // Update next player
            gameState.NextMoveByBlue = gameBrain.NextMoveByBlue;

            // Check for win condition
            var winCoords = gameBrain.CheckWin();
            if (winCoords != null)
            {
                gameState.Status = GameStatus.Finished;
            }
            else if (gameBrain.IsBoardFull())
            {
                gameState.Status = GameStatus.Finished;
            }

            // Save updated game state
            _gameRepository.Save(gameState);

            // Redirect back to GET page using PRG pattern
            var routeValues = new Dictionary<string, string>
            {
                ["gameId"] = gameId
            };
            
            // Preserve game mode in query string
            if (!string.IsNullOrEmpty(gameMode))
                routeValues["GameMode"] = gameMode;
            if (!string.IsNullOrEmpty(player1Type))
                routeValues["Player1Type"] = player1Type;
            if (!string.IsNullOrEmpty(player2Type))
                routeValues["Player2Type"] = player2Type;

            return RedirectToPage("/Game/Play", routeValues);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error processing move: {ex.Message}";
            return Page();
        }
    }
    
    /// <summary>
    /// Creates a GameBrain instance with appropriate AI players based on game mode
    /// </summary>
    /// <param name="gameState">Current game state</param>
    /// <param name="gameMode">Game mode (H2H, H2AI, AI2AI)</param>
    /// <param name="player1Type">Player 1 type (Human/Computer)</param>
    /// <param name="player2Type">Player 2 type (Human/Computer)</param>
    /// <returns>GameBrain instance with AI support</returns>
    private GameBrain CreateGameBrain(GameState gameState, string? gameMode, string? player1Type, string? player2Type)
    {
        // Determine player types based on game mode or explicit types
        var p1Type = DeterminePlayerType(player1Type, gameMode, isPlayer1: true);
        var p2Type = DeterminePlayerType(player2Type, gameMode, isPlayer1: false);
        
        return new GameBrain(
            new GameConfiguration
            {
                Name = gameState.Name,
                BoardWidth = gameState.BoardWidth,
                BoardHeight = gameState.BoardHeight,
                WinCondition = gameState.WinCondition,
                WrapAround = gameState.WrapAround
            },
            gameState.Player1Name,
            gameState.Player2Name,
            p1Type,
            p2Type
        );
    }
    
    /// <summary>
    /// Determines player type based on explicit type or game mode
    /// </summary>
    /// <param name="explicitType">Explicitly provided player type</param>
    /// <param name="gameMode">Game mode (H2H, H2AI, AI2AI)</param>
    /// <param name="isPlayer1">Whether this is player 1</param>
    /// <returns>Player type enum</returns>
    private EPlayerType DeterminePlayerType(string? explicitType, string? gameMode, bool isPlayer1)
    {
        // If explicit type is provided, use it
        if (!string.IsNullOrEmpty(explicitType))
        {
            return explicitType.Equals("Computer", StringComparison.OrdinalIgnoreCase)
                ? EPlayerType.Computer
                : EPlayerType.Human;
        }
        
        // Otherwise, determine based on game mode
        return gameMode switch
        {
            "H2AI" when isPlayer1 => EPlayerType.Human,
            "H2AI" when !isPlayer1 => EPlayerType.Computer,
            "AI2AI" => EPlayerType.Computer,
            _ => EPlayerType.Human // Default to H2H
        };
    }
}