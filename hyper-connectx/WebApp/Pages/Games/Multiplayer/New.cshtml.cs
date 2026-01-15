using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Games.Multiplayer;

public class NewModel : PageModel
{
    [BindProperty]
    public string GameName { get; set; } = "Multiplayer game";

    public bool Created { get; set; }

    public string SeatALink { get; set; } = "";
    public string SeatBLink { get; set; } = "";
    public string? SpectatorLink { get; set; }

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        // Placeholder scaffold only.
        // Next steps (requires editing existing files):
        // - create GameEntity + per-game TokenSalt
        // - create 2 seat tokens (and optional spectator/admin) in GameTokens table
        // - persist via EF or JSON provider behind IRepository
        // - build links: /Games/Join/{gameId}?t={token}
        Created = true;

        var fakeGameId = Guid.NewGuid().ToString();
        SeatALink = $"/Games/Join/{fakeGameId}?t=TODO_TOKEN_A";
        SeatBLink = $"/Games/Join/{fakeGameId}?t=TODO_TOKEN_B";
        SpectatorLink = $"/Games/Join/{fakeGameId}?t=TODO_TOKEN_SPECTATOR";

        return Page();
    }
}
