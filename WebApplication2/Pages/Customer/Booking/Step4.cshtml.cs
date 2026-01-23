using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication2.BookingWizard;
using WebApplication2.Domain.Entities;
using WebApplication2.Domain.Photography;
using WebApplication2.Domain.Repositories;

namespace WebApplication2.Pages.Customer.Booking;

[Authorize(Roles = "Customer")]
public class Step4Model : PageModel
{
    private readonly BookingDraftService _bookingDraftService;
    private readonly PricingService _pricingService;
    private readonly ClientRepository _clientRepository;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly EquipmentRepository _equipmentRepository;

    public Step4Model(
        BookingDraftService bookingDraftService,
        PricingService pricingService,
        ClientRepository clientRepository,
        UserManager<IdentityUser> userManager,
        EquipmentRepository equipmentRepository)
    {
        _bookingDraftService = bookingDraftService ?? throw new ArgumentNullException(nameof(bookingDraftService));
        _pricingService = pricingService ?? throw new ArgumentNullException(nameof(pricingService));
        _clientRepository = clientRepository ?? throw new ArgumentNullException(nameof(clientRepository));
        _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
        _equipmentRepository = equipmentRepository ?? throw new ArgumentNullException(nameof(equipmentRepository));
    }

    public PricingService.PricingResult? Pricing { get; private set; }

    public List<PricingLineItem> EquipmentLineItems { get; private set; } = new();

    public int RequestedAssistantCount { get; private set; }

    public List<PricingLineItem> AssistantLineItems { get; private set; } = new();

    public class PricingLineItem
    {
        public string Label { get; set; } = string.Empty;

        // null => intentionally not shown (e.g., per-equipment pricing is not available from PricingService)
        public decimal? Amount { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var draft = await _bookingDraftService.GetDraftAsync();

        if (draft?.StudioSpaceId is null || draft.StartDateTime is null || draft.EndDateTime is null)
        {
            return RedirectToPage("/Customer/Booking/Step1");
        }

        int? clientId = await ResolveClientIdAsync();
        if (clientId is null)
        {
            // No known client mapping exists yet; redirect to Step1 as a safe fallback for the wizard.
            return RedirectToPage("/Customer/Booking/Step1");
        }

        var bookingAssistants = BuildBookingAssistantsFromDraft(draft);
        var bookingEquipment = BuildBookingEquipmentFromDraft(draft);

        Pricing = _pricingService.CalculatePrice(
            clientId.Value,
            draft.StudioSpaceId.Value,
            DateTime.SpecifyKind(draft.StartDateTime.Value.UtcDateTime, DateTimeKind.Utc),
            DateTime.SpecifyKind(draft.EndDateTime.Value.UtcDateTime, DateTimeKind.Utc),
            bookingAssistants,
            bookingEquipment);

        RequestedAssistantCount = Math.Max(0, draft.SelectedAssistantCount ?? (draft.SelectedAssistantIds?.Count ?? 0));
        EquipmentLineItems = BuildEquipmentLineItems(draft, Pricing);
        AssistantLineItems = BuildAssistantLineItems(RequestedAssistantCount, Pricing);

        return Page();
    }

    public IActionResult OnPostConfirm()
    {
        // No persistence / locking at this step.
        return RedirectToPage("/Customer/Booking/Step5");
    }

    private async Task<int?> ResolveClientIdAsync()
    {
        // UI/glue: bind Client to authenticated Identity user; customer never enters ClientId.
        await Task.Yield();

        var identityUserId = _userManager.GetUserId(User);
        var email = User?.Identity?.Name;

        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return null;
        }

        var clients = _clientRepository.GetAll();

        var existing = clients.FirstOrDefault(c =>
            string.Equals(c.CreatedByUserId, identityUserId, StringComparison.Ordinal) ||
            string.Equals(c.UpdatedByUserId, identityUserId, StringComparison.Ordinal));

        if (existing != null)
        {
            return existing.Id;
        }

        // Auto-provision a Client for this authenticated customer.
        int newId = clients.Count == 0 ? 1 : clients.Max(c => c.Id) + 1;

        var created = new Client
        {
            Id = newId,
            Name = string.IsNullOrWhiteSpace(email) ? "Customer" : email,
            ContactInfo = email,
            Notes = null,
            TierStatus = null,
            LifetimeSpend = 0m,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedByUserId = identityUserId,
            UpdatedByUserId = identityUserId
        };

        _clientRepository.Add(created);
        return created.Id;
    }

    private static List<BookingAssistant> BuildBookingAssistantsFromDraft(BookingDraft draft)
    {
        // Wizard Step3 stores a count and clears ids. Pricing uses BookingAssistant.Hours.
        int count = Math.Max(0, draft.SelectedAssistantCount ?? (draft.SelectedAssistantIds?.Count ?? 0));
        if (count == 0)
        {
            return new List<BookingAssistant>();
        }

        // Each assistant contributes full booking hours; assistant identity is irrelevant for price calculation here.
        decimal hours = (decimal)(draft.EndDateTime!.Value - draft.StartDateTime!.Value).TotalHours;
        if (hours < 0m) hours = 0m;

        var result = new List<BookingAssistant>(count);
        for (int i = 0; i < count; i++)
        {
            result.Add(new BookingAssistant
            {
                AssistantId = 0, // Unknown at this stage
                Hours = hours
            });
        }

        return result;
    }

    private static List<BookingEquipment> BuildBookingEquipmentFromDraft(BookingDraft draft)
    {
        var selections = draft.SelectedEquipment ?? new List<BookingDraftEquipmentSelection>();

        return selections
            .Where(x => x != null && x.EquipmentId > 0 && x.Quantity > 0)
            .GroupBy(x => x.EquipmentId)
            .Select(g => new BookingEquipment
            {
                EquipmentId = g.Key,
                Quantity = g.Last().Quantity
            })
            .ToList();
    }

    private List<PricingLineItem> BuildEquipmentLineItems(BookingDraft draft, PricingService.PricingResult? pricing)
    {
        var result = new List<PricingLineItem>();

        if (pricing == null)
        {
            return result;
        }

        // PricingService exposes only an aggregated "EquipmentRentalCost" adjustment,
        // so per-item prices must NOT be displayed here.
        foreach (var sel in (draft.SelectedEquipment ?? new List<BookingDraftEquipmentSelection>()).Where(x => x.Quantity > 0))
        {
            var eq = _equipmentRepository.GetById(sel.EquipmentId);
            string label = eq == null
                ? $"Equipment #{sel.EquipmentId} x{sel.Quantity}"
                : $"{eq.Name} x{sel.Quantity}";

            result.Add(new PricingLineItem { Label = label, Amount = null });
        }

        var equipmentAdj = pricing.SurchargesApplied?.FirstOrDefault(a =>
            string.Equals(a.Name, "EquipmentRentalCost", StringComparison.OrdinalIgnoreCase));

        if (equipmentAdj != null)
        {
            // Always show subtotal when PricingService reports it (even if 0.00).
            result.Add(new PricingLineItem { Label = "Equipment subtotal", Amount = equipmentAdj.Amount });
        }

        return result;
    }

    private static List<PricingLineItem> BuildAssistantLineItems(int requestedAssistantCount, PricingService.PricingResult? pricing)
    {
        var result = new List<PricingLineItem>();

        if (requestedAssistantCount > 0)
        {
            result.Add(new PricingLineItem
            {
                Label = $"Requested assistants: {requestedAssistantCount}",
                Amount = null
            });
        }

        var assistantAdj = pricing?.SurchargesApplied?.FirstOrDefault(a =>
            string.Equals(a.Name, "AssistantCost", StringComparison.OrdinalIgnoreCase));

        if (assistantAdj != null)
        {
            // Always show subtotal when PricingService reports it (even if 0.00).
            result.Add(new PricingLineItem { Label = "Assistants subtotal", Amount = assistantAdj.Amount });
        }

        return result;
    }
}