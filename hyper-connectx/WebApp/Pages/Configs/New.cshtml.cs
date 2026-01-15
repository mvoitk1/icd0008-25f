using System.ComponentModel.DataAnnotations;
using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Configs;

public class NewModel : PageModel
{
    private readonly IRepository<GameConfiguration, string> _configRepo;

    public NewModel(IRepository<GameConfiguration, string> configRepo)
    {
        _configRepo = configRepo;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = "Custom";

        [Range(3, 20)]
        public int BoardWidth { get; set; } = 7;

        [Range(3, 20)]
        public int BoardHeight { get; set; } = 6;

        [Range(3, 10)]
        public int WinCondition { get; set; } = 4;

        public bool WrapAround { get; set; }
    }

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var config = new GameConfiguration
        {
            // leave Id empty so EF can generate it for new configs; JSON repo doesn't need Id.
            Name = Input.Name.Trim(),
            BoardWidth = Input.BoardWidth,
            BoardHeight = Input.BoardHeight,
            WinCondition = Input.WinCondition,
            WrapAround = Input.WrapAround
        };

        _configRepo.Save(config);

        return RedirectToPage("/Configs/Index");
    }
}