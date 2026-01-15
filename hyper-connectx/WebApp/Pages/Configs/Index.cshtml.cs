using BLL;
using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApp.Pages.Configs;

public class IndexModel : PageModel
{
    private readonly IRepository<GameConfiguration, string> _configRepo;

    public IndexModel(IRepository<GameConfiguration, string> configRepo)
    {
        _configRepo = configRepo;
    }

    public List<(string id, string name)> Configurations { get; private set; } = new();

    [TempData]
    public string? Message { get; set; }

    public void OnGet()
    {
        Configurations = _configRepo.List().Select(x => (x.id, x.Item2)).ToList();
    }

    public IActionResult OnPostDelete(string configId)
    {
        try
        {
            _configRepo.Delete(configId);
            Message = "Configuration deleted.";
        }
        catch (InvalidOperationException ex)
        {
            Message = ex.Message;
        }

        return RedirectToPage("/Configs/Index");
    }
}