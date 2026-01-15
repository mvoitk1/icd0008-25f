using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Games;

public class CreatedModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public Guid GameId { get; set; }

    [TempData] public string? Seat1Token { get; set; }
    [TempData] public string? Seat2Token { get; set; }

    public string? Error { get; private set; }

    public string Seat1JoinUrl { get; private set; } = default!;
    public string Seat2JoinUrl { get; private set; } = default!;

    public IActionResult OnGet()
    {
        if (GameId == Guid.Empty)
        {
            Error = "Missing game id.";
            return Page();
        }

        if (string.IsNullOrWhiteSpace(Seat1Token) || string.IsNullOrWhiteSpace(Seat2Token))
        {
            Error = "Join links expired (tokens were already shown once). Create a new game to get fresh links.";
            return Page();
        }

        Seat1JoinUrl = Url.Page("/Games/Join", values: new { gameId = GameId, t = Seat1Token }) ?? $"/Games/Join/{GameId}?t={Seat1Token}";
        Seat2JoinUrl = Url.Page("/Games/Join", values: new { gameId = GameId, t = Seat2Token }) ?? $"/Games/Join/{GameId}?t={Seat2Token}";

        return Page();
    }
}
