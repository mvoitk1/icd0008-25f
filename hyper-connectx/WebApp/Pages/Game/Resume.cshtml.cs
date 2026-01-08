using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Game;

public class ResumeModel : PageModel
{
    private readonly IRepository<GameState, GameSummary> _gameRepository;

    public ResumeModel(IRepository<GameState, GameSummary> gameRepository)
    {
        _gameRepository = gameRepository;
    }

    public List<GameSummary> Games { get; set; } = new();

    public void OnGet()
    {
        try
        {
            var gameList = _gameRepository.List();
            Games = gameList.Select(g => g.Item2).ToList();
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error loading games: {ex.Message}";
        }
    }

    public IActionResult OnPostDelete(string id)
    {
        try
        {
            _gameRepository.Delete(id);
            TempData["SuccessMessage"] = "Game deleted successfully!";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error deleting game: {ex.Message}";
        }

        return RedirectToPage();
    }
}