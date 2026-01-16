using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Games;

public class NewModel : PageModel
{
    private readonly IRepository<GameConfiguration, string> _configRepo;
    private readonly IRepository<GameState, GameSummary> _gameRepo;
    private readonly AppDbContext? _dbContext;

    public NewModel(IRepository<GameConfiguration, string> configRepo, IRepository<GameState, GameSummary> gameRepo, AppDbContext? dbContext = null)
    {
        _configRepo = configRepo;
        _gameRepo = gameRepo;
        _dbContext = dbContext;
    }

    public List<(string id, string name)> Configurations { get; private set; } = new();

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [TempData] public string? Seat1Token { get; set; }
    [TempData] public string? Seat2Token { get; set; }

    public class InputModel
    {
        public string? Name { get; set; }

        public string? ConfigurationId { get; set; }

        public string Player1Name { get; set; } = "Player 1";
        public string Player2Name { get; set; } = "Player 2";

        public EPlayerType Player1Type { get; set; } = EPlayerType.Human;
        public EPlayerType Player2Type { get; set; } = EPlayerType.Human;

        /// <summary>
        /// Mutually exclusive with <see cref="Player1Type"/>/<see cref="Player2Type"/>.
        /// If selected, game is created as remote-link multiplayer with two join URLs.
        /// </summary>
        public bool HumanRemoteLink { get; set; }

        // Per-game override (requested): cylindrical / wrap-around toggle belongs to the New Game screen.
        public bool WrapAround { get; set; }
    }

    public void OnGet()
    {
        Configurations = _configRepo.List().Select(x => (x.id, x.Item2)).ToList();
        if (string.IsNullOrWhiteSpace(Input.ConfigurationId) && Configurations.Count > 0)
        {
            Input.ConfigurationId = Configurations[0].id;
        }
    }

    public IActionResult OnPost()
    {
        Configurations = _configRepo.List().Select(x => (x.id, x.Item2)).ToList();

        if (string.IsNullOrWhiteSpace(Input.ConfigurationId))
        {
            ModelState.AddModelError(nameof(Input.ConfigurationId), "Configuration is required.");
            return Page();
        }

        var config = _configRepo.Load(Input.ConfigurationId);

        // Wrap-around is a per-game setting. For EF persistence, the game reads wrap-around from its linked configuration.
        // To keep the setting locked per game without changing the database schema, we clone the configuration when needed.
        if (config.WrapAround != Input.WrapAround)
        {
            var cloned = new GameConfiguration
            {
                Id = Guid.Empty,
                Name = config.Name + " (wrap " + (Input.WrapAround ? "on" : "off") + ")",
                BoardWidth = config.BoardWidth,
                BoardHeight = config.BoardHeight,
                WinCondition = config.WinCondition,
                WrapAround = Input.WrapAround
            };

            var newConfigId = _configRepo.Save(cloned);
            config = _configRepo.Load(newConfigId);
        }

        var state = new GameState
        {
            Id = Guid.NewGuid().ToString(),
            Name = string.IsNullOrWhiteSpace(Input.Name) ? "New Game" : Input.Name.Trim(),
            SavedAt = DateTime.UtcNow,
            Player1Name = Input.Player1Name.Trim(),
            Player2Name = Input.Player2Name.Trim(),
            Player1Type = Input.Player1Type,
            Player2Type = Input.Player2Type,
            GameMode = Input.HumanRemoteLink ? EGameMode.RemoteLink : EGameMode.Local,
            NextMoveByBlue = true,
            Status = GameStatus.InProgress,
            ConfigurationId = config.Id.ToString(),
            BoardWidth = config.BoardWidth,
            BoardHeight = config.BoardHeight,
            WinCondition = config.WinCondition,
            WrapAround = Input.WrapAround, // override per game
            Moves = new List<GameMove>()
        };

        var gameId = _gameRepo.Save(state);

        // Local flow must remain exactly as before.
        if (!Input.HumanRemoteLink)
        {
            return RedirectToPage("/Games/Play", new { gameId });
        }

        // Remote-link flow: must be persistence-provider agnostic.
        // Token mechanism exists only for EF multiplayer today, so keep within strict scope:
        // 1) Do not hard-depend on EF types here.
        // 2) If persistence backend isn't EF, fail with a clear message.
        if (_dbContext == null)
        {
            ModelState.AddModelError(string.Empty, "Remote-link games require EF persistence provider.");
            return Page();
        }

        var gameGuid = Guid.Parse(gameId);

        var gameEntity = _dbContext.Games.First(g => g.Id == gameGuid);
        var (seat1Token, seat2Token) = MultiplayerTokenService.EnsureSeatTokensForNewGame(_dbContext, gameEntity);
        _dbContext.SaveChanges();

        Seat1Token = seat1Token;
        Seat2Token = seat2Token;

        return RedirectToPage("/Games/Created", new { gameId = gameGuid });
    }
}