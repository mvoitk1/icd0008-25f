using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Games;

public class ResumeModel : PageModel
{
    private readonly IRepository<GameState, GameSummary> _gameRepo;

    public ResumeModel(IRepository<GameState, GameSummary> gameRepo)
    {
        _gameRepo = gameRepo;
    }

    public List<(string id, GameSummary summary)> Games { get; private set; } = new();

    [TempData]
    public string? Message { get; set; }

    public void OnGet()
    {
        // Resume must contain ONLY paused/in-progress games (never finished).
        Games = _gameRepo.List()
            .Where(x => x.Item2.Status == GameStatus.InProgress)
            .ToList();
    }

    public IActionResult OnPostDelete(string gameId)
    {
        _gameRepo.Delete(gameId);
        Message = "Game deleted.";
        return RedirectToPage("/Games/Resume");
    }
}