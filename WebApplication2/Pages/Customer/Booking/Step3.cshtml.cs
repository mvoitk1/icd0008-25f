using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication2.BookingWizard;
using WebApplication2.Domain.Entities;
using WebApplication2.Domain.Repositories;

namespace WebApplication2.Pages.Customer.Booking;

[Authorize(Roles = "Customer")]
public class Step3Model : PageModel
{
    private readonly BookingDraftService _bookingDraftService;
    private readonly EquipmentRepository _equipmentRepository;
    private readonly AssistantRepository _assistantRepository;

    public Step3Model(
        BookingDraftService bookingDraftService,
        EquipmentRepository equipmentRepository,
        AssistantRepository assistantRepository)
    {
        _bookingDraftService = bookingDraftService;
        _equipmentRepository = equipmentRepository;
        _assistantRepository = assistantRepository;
    }

    public List<Equipment> AvailableEquipment { get; private set; } = new();

    public List<Assistant> AvailableAssistants { get; private set; } = new();

    /// <summary>
    /// Keys are equipment ids. Values are quantities (only positive values are persisted).
    /// Name is rendered as EquipmentQuantities[ID] in the form.
    /// </summary>
    [BindProperty]
    public Dictionary<int, int> EquipmentQuantities { get; set; } = new();

    /// <summary>
    /// Minimal assistant selection: customer chooses a count (0+).
    /// </summary>
    [BindProperty]
    public int AssistantCount { get; set; }

    public IActionResult OnGet()
    {
        var draft = _bookingDraftService.GetDraft();

        if (draft?.StudioSpaceId is null || draft.StartDateTime is null || draft.EndDateTime is null)
        {
            return RedirectToPage("/Customer/Booking/Step1");
        }

        LoadOptions();

        // Pre-fill equipment quantities from draft.
        EquipmentQuantities = draft.SelectedEquipment
            .Where(x => x.Quantity > 0)
            .GroupBy(x => x.EquipmentId)
            .ToDictionary(g => g.Key, g => g.Last().Quantity);

        // Ensure the binder sees keys for all rows so posted values always map correctly.
        // (If the form input name contains keys that are not present here, binding may yield an empty dictionary.)
        foreach (var equipment in AvailableEquipment)
        {
            EquipmentQuantities.TryAdd(equipment.Id, 0);
        }

        // Pre-fill assistant count (fallback to number of selected assistant ids, if any).
        AssistantCount = draft.SelectedAssistantCount ?? (draft.SelectedAssistantIds?.Count ?? 0);

        return Page();
    }

    public IActionResult OnPost()
    {
        var draft = _bookingDraftService.GetDraft();

        if (draft?.StudioSpaceId is null || draft.StartDateTime is null || draft.EndDateTime is null)
        {
            return RedirectToPage("/Customer/Booking/Step1");
        }

        LoadOptions();

        // Normalize equipment selections: ignore missing/non-positive quantities.
        var normalizedEquipment = (EquipmentQuantities ?? new Dictionary<int, int>())
            .Where(kvp => kvp.Value > 0)
            .Select(kvp => new BookingDraftEquipmentSelection
            {
                EquipmentId = kvp.Key,
                Quantity = kvp.Value
            })
            .ToList();

        draft.SelectedEquipment = normalizedEquipment;

        // Minimal assistant selection: store count; clear ids to avoid ambiguity in later steps.
        draft.SelectedAssistantCount = AssistantCount < 0 ? 0 : AssistantCount;
        draft.SelectedAssistantIds = new List<int>();

        _bookingDraftService.SaveDraft(draft);

        // Placeholder next step (not implemented here).
        return RedirectToPage("/Customer/Booking/Step4");
    }

    private void LoadOptions()
    {
        AvailableEquipment = _equipmentRepository.GetAll()
            .Where(e => e.IsActive)
            .OrderBy(e => e.Name)
            .ToList();

        AvailableAssistants = _assistantRepository.GetAll()
            .Where(a => a.IsActive)
            .OrderBy(a => a.Name)
            .ToList();

        // Defensive: in case entities are seeded but marked inactive by mistake,
        // fall back to showing all to avoid empty UI when the repo has data.
        if (AvailableEquipment.Count == 0 && _equipmentRepository.Count() > 0)
        {
            AvailableEquipment = _equipmentRepository.GetAll()
                .OrderBy(e => e.Name)
                .ToList();
        }

        if (AvailableAssistants.Count == 0 && _assistantRepository.Count() > 0)
        {
            AvailableAssistants = _assistantRepository.GetAll()
                .OrderBy(a => a.Name)
                .ToList();
        }
    }

    public int GetDraftQuantity(int equipmentId)
    {
        return EquipmentQuantities != null && EquipmentQuantities.TryGetValue(equipmentId, out var q) ? q : 0;
    }
}