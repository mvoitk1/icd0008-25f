using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace WebApp.Pages.Game;

public class PlayModel : PageModel
{
    private readonly IRepository<GameState, GameSummary> _gameRepository;
    private readonly IRepository<GameConfiguration, string> _configRepository;

    public PlayModel(
        IRepository<GameState, GameSummary> gameRepository,
        IRepository<GameConfiguration, string> configRepository)
    {
        _gameRepository = gameRepository;
        _configRepository = configRepository;
    }

    public GameState GameState { get; set; } = new();
    public GameBrain GameBrain { get; set; } = new(new GameConfiguration(), "Player 1", "Player 2", EPlayerType.Human, EPlayerType.Human);
    public bool IsCurrentPlayerAI { get; set; } = false;

    public void OnGet(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            RedirectToPage("/Game/Resume");
            return;
        }

        try
        {
            GameState = _gameRepository.Load(id);
            GameBrain = new GameBrain(GameState);
            
            // Check if current player is AI
            IsCurrentPlayerAI = GameBrain.IsCurrentPlayerAI();
            
            // If it's AI's turn, make the move
            if (IsCurrentPlayerAI)
            {
                MakeAIMove();
            }
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error loading game: {ex.Message}";
            RedirectToPage("/Game/Resume");
        }
    }

    public IActionResult OnPost(string id, int column)
    {
        if (string.IsNullOrEmpty(id))
        {
            return RedirectToPage("/Game/Resume");
        }

        try
        {
            GameState = _gameRepository.Load(id);
            GameBrain = new GameBrain(GameState);

            // Validate move
            if (column < 0 || column >= GameState.BoardWidth)
            {
                TempData["ErrorMessage"] = "Invalid column selected.";
                return RedirectToPage("/Game/Play", new { id = id });
            }

            // Make human move
            if (GameBrain.MakeMove(column))
            {
                // Update game state with the move
                GameState.Moves.Add(new GameMove
                {
                    Column = column,
                    ByBlue = GameBrain.NextMoveByBlue // Note: NextMoveByBlue is flipped after MakeMove
                });

                // Check for win
                var winCoords = GameBrain.CheckWin();
                if (winCoords != null)
                {
                    GameState.Status = GameStatus.Finished;
                    TempData["SuccessMessage"] = $"Game over! {(GameState.NextMoveByBlue ? GameState.Player2Name : GameState.Player1Name)} wins!";
                }
                else if (GameBrain.IsBoardFull())
                {
                    GameState.Status = GameStatus.Finished;
                    TempData["InfoMessage"] = "Game over! It's a draw!";
                }

                // Save the updated game state
                _gameRepository.Save(GameState);
            }
            else
            {
                TempData["ErrorMessage"] = "Column is full. Please choose another column.";
            }
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error making move: {ex.Message}";
        }

        return RedirectToPage("/Game/Play", new { id = id });
    }

    public IActionResult OnPostSave(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return RedirectToPage("/Game/Resume");
        }

        try
        {
            GameState = _gameRepository.Load(id);
            _gameRepository.Save(GameState);
            TempData["SuccessMessage"] = "Game saved successfully!";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error saving game: {ex.Message}";
        }

        return RedirectToPage("/Game/Play", new { id = id });
    }

    private void MakeAIMove()
    {
        try
        {
            var aiColumn = GameBrain.GetAIMove();
            if (aiColumn >= 0 && GameBrain.MakeMove(aiColumn))
            {
                // Update game state with AI move
                GameState.Moves.Add(new GameMove
                {
                    Column = aiColumn,
                    ByBlue = GameBrain.NextMoveByBlue // Note: NextMoveByBlue is flipped after MakeMove
                });

                // Check for win
                var winCoords = GameBrain.CheckWin();
                if (winCoords != null)
                {
                    GameState.Status = GameStatus.Finished;
                    TempData["SuccessMessage"] = $"Game over! {(GameState.NextMoveByBlue ? GameState.Player2Name : GameState.Player1Name)} wins!";
                }
                else if (GameBrain.IsBoardFull())
                {
                    GameState.Status = GameStatus.Finished;
                    TempData["InfoMessage"] = "Game over! It's a draw!";
                }

                // Save the updated game state
                _gameRepository.Save(GameState);
            }
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error making AI move: {ex.Message}";
        }
    }
}