using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebApplication2.BookingWizard;
using WebApplication2.Domain.Repositories;

namespace WebApplication2.Pages.Customer.Booking;

[Authorize(Roles = "Customer")]
public class Step1Model : PageModel
{
    private readonly BookingDraftService _bookingDraftService;
    private readonly StudioSpaceRepository _studioSpaceRepository;

    public Step1Model(BookingDraftService bookingDraftService, StudioSpaceRepository studioSpaceRepository)
    {
        _bookingDraftService = bookingDraftService;
        _studioSpaceRepository = studioSpaceRepository;
    }

    [BindProperty]
    [Required(ErrorMessage = "Room is required.")]
    public int? StudioSpaceId { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Start date/time is required.")]
    [DataType(DataType.DateTime)]
    public DateTimeOffset? StartDateTime { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "End date/time is required.")]
    [DataType(DataType.DateTime)]
    public DateTimeOffset? EndDateTime { get; set; }

    public List<SelectListItem> StudioSpaces { get; private set; } = new();

    public void OnGet()
    {
        LoadStudioSpaces();

        var draft = _bookingDraftService.GetDraft();

        StudioSpaceId = draft.StudioSpaceId;
        StartDateTime = draft.StartDateTime;
        EndDateTime = draft.EndDateTime;
    }

    public IActionResult OnPost()
    {
        LoadStudioSpaces();

        if (StartDateTime.HasValue && EndDateTime.HasValue && EndDateTime.Value <= StartDateTime.Value)
        {
            ModelState.AddModelError(nameof(EndDateTime), "End date/time must be after start date/time.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var draft = _bookingDraftService.GetDraft();
        draft.StudioSpaceId = StudioSpaceId;
        draft.StartDateTime = StartDateTime;
        draft.EndDateTime = EndDateTime;

        _bookingDraftService.SaveDraft(draft);

        // Placeholder next step. If the page doesn't exist, stay on this page.
        return RedirectToPage("./Step2");
    }

    private void LoadStudioSpaces()
    {
        var spaces = _studioSpaceRepository.GetAll();

        StudioSpaces = spaces
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = BuildStudioSpaceLabel(s)
            })
            .ToList();
    }

    private static string BuildStudioSpaceLabel(Domain.Entities.StudioSpace s)
    {
        string name = string.IsNullOrWhiteSpace(s.Name) ? $"Room #{s.Id}" : s.Name;

        // Best-effort: infer size (m²) from Attributes if present (keeps PricingService as pricing authority).
        // Accepted examples: "Size: 45 m²", "45m2", "Size=45".
        string sizePart = string.Empty;
        if (!string.IsNullOrWhiteSpace(s.Attributes))
        {
            var digits = new string(s.Attributes.Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out var size) && size > 0)
            {
                sizePart = $" • {size} m²";
            }
        }

        string pricePart = $" • €{s.HourlyRate:0.##}/hour";
        return $"{name}{sizePart}{pricePart}";
    }
}