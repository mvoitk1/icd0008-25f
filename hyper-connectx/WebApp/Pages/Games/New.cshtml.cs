using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace WebApp.Pages.Games;

public class NewModel : PageModel
{
    private readonly IRepository<GameConfiguration, string> _configRepository;
    private readonly IRepository<GameState, GameSummary> _gameRepository;

    public NewModel(
        IRepository<GameConfiguration, string> configRepository,
        IRepository<GameState, GameSummary> gameRepository)
    {
        _configRepository = configRepository;
        _gameRepository = gameRepository;
    }

    [BindProperty]
    public GameInputModel Game { get; set; } = new();

    public List<SelectListItem> Configurations { get; set; } = new();
    public GameConfiguration? SelectedConfiguration { get; set; } = null;

    public void OnGet(string? configId = null)
    {
        LoadConfigurations();
        
        if (!string.IsNullOrEmpty(configId))
        {
            try
            {
                SelectedConfiguration = _configRepository.Load(configId);
                Game.ConfigurationId = configId;
            }
            catch
            {
                // Configuration not found, will be handled in validation
            }
        }
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            LoadConfigurations();
            return Page();
        }

        if (string.IsNullOrEmpty(Game.ConfigurationId))
        {
            ModelState.AddModelError("Game.ConfigurationId", "Please select a game configuration.");
            LoadConfigurations();
            return Page();
        }

        try
        {
            var config = _configRepository.Load(Game.ConfigurationId);
            var gameState = new GameState
            {
                Name = $"{Game.Player1Name} vs {Game.Player2Name}",
                Player1Name = Game.Player1Name,
                Player2Name = Game.Player2Name,
                BoardWidth = config.BoardWidth,
                BoardHeight = config.BoardHeight,
                WinCondition = config.WinCondition,
                WrapAround = config.WrapAround,
                ConfigurationId = config.Id.ToString(),
                Status = GameStatus.InProgress
            };

            var gameId = _gameRepository.Save(gameState);
            
            // Determine game mode based on player types
            string gameMode = (Game.Player1Type, Game.Player2Type) switch
            {
                (EPlayerType.Human, EPlayerType.Human) => "H2H",
                (EPlayerType.Human, EPlayerType.Computer) => "H2AI",
                (EPlayerType.Computer, EPlayerType.Human) => "H2AI",
                (EPlayerType.Computer, EPlayerType.Computer) => "AI2AI",
                _ => "H2H"
            };
            
            // Redirect to Play page with game mode information
            return RedirectToPage("/Game/Play", new
            {
                gameId = gameId,
                GameMode = gameMode,
                Player1Type = Game.Player1Type.ToString(),
                Player2Type = Game.Player2Type.ToString()
            });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Error creating game: {ex.Message}");
            LoadConfigurations();
            return Page();
        }
    }

    private void LoadConfigurations()
    {
        var configs = _configRepository.List();
        Configurations = configs
            .Select(c => new SelectListItem
            {
                Value = c.id,
                Text = c.Item2
            })
            .ToList();
    }
}

public class GameInputModel
{
    [Required]
    [Display(Name = "Player 1 Name")]
    [StringLength(50, ErrorMessage = "Player name cannot exceed 50 characters")]
    public string Player1Name { get; set; } = "Player 1";

    [Required]
    [Display(Name = "Player 2 Name")]
    [StringLength(50, ErrorMessage = "Player name cannot exceed 50 characters")]
    public string Player2Name { get; set; } = "Player 2";

    [Required]
    [Display(Name = "Game Configuration")]
    public string ConfigurationId { get; set; } = string.Empty;

    public EPlayerType Player1Type { get; set; } = EPlayerType.Human;
    public EPlayerType Player2Type { get; set; } = EPlayerType.Human;
}