using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace WebApp.Pages.Game;

public class ConfigurationsModel : PageModel
{
    private readonly IRepository<GameConfiguration, string> _configRepository;

    public ConfigurationsModel(IRepository<GameConfiguration, string> configRepository)
    {
        _configRepository = configRepository;
    }

    public List<SelectListItem> Configurations { get; set; } = new();

    [BindProperty]
    public NewConfigModel NewConfig { get; set; } = new();

    public void OnGet()
    {
        LoadConfigurations();
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            LoadConfigurations();
            return Page();
        }

        try
        {
            var config = new GameConfiguration
            {
                Name = NewConfig.Name,
                BoardWidth = NewConfig.BoardWidth,
                BoardHeight = NewConfig.BoardHeight,
                WinCondition = NewConfig.WinCondition,
                WrapAround = NewConfig.WrapAround
            };

            _configRepository.Save(config);
            TempData["SuccessMessage"] = "Configuration added successfully!";
            
            // Clear the form
            NewConfig = new NewConfigModel();
            LoadConfigurations();
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error adding configuration: {ex.Message}";
            LoadConfigurations();
        }

        return Page();
    }

    public IActionResult OnPostDelete(string id)
    {
        try
        {
            _configRepository.Delete(id);
            TempData["SuccessMessage"] = "Configuration deleted successfully!";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error deleting configuration: {ex.Message}";
        }

        return RedirectToPage();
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

public class NewConfigModel
{
    [Required]
    [Display(Name = "Configuration Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Range(4, 20, ErrorMessage = "Board width must be between 4 and 20")]
    [Display(Name = "Board Width")]
    public int BoardWidth { get; set; } = 7;

    [Required]
    [Range(4, 20, ErrorMessage = "Board height must be between 4 and 20")]
    [Display(Name = "Board Height")]
    public int BoardHeight { get; set; } = 6;

    [Required]
    [Range(2, 10, ErrorMessage = "Win condition must be between 2 and 10")]
    [Display(Name = "Win Condition")]
    public int WinCondition { get; set; } = 4;

    [Display(Name = "Enable Wrap Around")]
    public bool WrapAround { get; set; } = false;
}