using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages;

public class HistoryModel : PageModel
{
    private readonly IRepository<GameState, GameSummary> _gameRepo;

    public HistoryModel(IRepository<GameState, GameSummary> gameRepo)
    {
        _gameRepo = gameRepo;
    }

    public List<(string id, GameSummary summary)> Games { get; private set; } = new();

    public void OnGet()
    {
        // History must contain ONLY finished games (never resumable).
        Games = _gameRepo.List()
            .Where(x => x.Item2.Status == GameStatus.Finished)
            .ToList();
    }
}
