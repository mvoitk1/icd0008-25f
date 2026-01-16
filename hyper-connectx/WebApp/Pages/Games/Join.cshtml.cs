using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Games;

public class JoinModel : PageModel
{
    // Multiplayer token validation is EF-only today.
    // Keep the dependency optional and fail gracefully when running JSON persistence.
    private readonly AppDbContext? _db;

    public JoinModel(AppDbContext? db = null)
    {
        _db = db;
    }

    [BindProperty(SupportsGet = true)]
    public Guid GameId { get; set; }

    [BindProperty(SupportsGet = true, Name = "t")]
    public string? Token { get; set; }

    public string? Error { get; set; }

    public IActionResult OnGet()
    {
        if (GameId == Guid.Empty)
        {
            Error = "Missing game id.";
            return Page();
        }

        if (string.IsNullOrWhiteSpace(Token))
        {
            Error = "Missing token.";
            return Page();
        }

        if (_db == null)
        {
            Error = "Join requires EF persistence provider.";
            return Page();
        }

        // Validate token (fail fast). Do NOT store it in cookies (shared across tabs).
        var seatIndex = MultiplayerTokenService.ResolveSeatIndexAsync(_db, GameId, Token!, HttpContext.RequestAborted)
            .GetAwaiter()
            .GetResult();

        if (seatIndex is null)
        {
            Error = "Invalid token.";
            return Page();
        }

        // Keep token in URL. Do not redirect to a clean URL.
        return Redirect($"/Games/Play/{GameId}?t={Uri.EscapeDataString(Token!.Trim())}");
    }
}
