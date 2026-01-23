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
public class Step5Model : PageModel
{
    private readonly BookingDraftService _bookingDraftService;
    private readonly AvailabilityService _availabilityService;
    private readonly PricingService _pricingService;
    private readonly BookingService _bookingService;
    private readonly ClientRepository _clientRepository;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly EquipmentRepository _equipmentRepository;
    private readonly StudioSpaceRepository _studioSpaceRepository;
    private readonly ShootTypeRepository _shootTypeRepository;

    public Step5Model(
        BookingDraftService bookingDraftService,
        AvailabilityService availabilityService,
        PricingService pricingService,
        BookingService bookingService,
        ClientRepository clientRepository,
        UserManager<IdentityUser> userManager,
        EquipmentRepository equipmentRepository,
        StudioSpaceRepository studioSpaceRepository,
        ShootTypeRepository shootTypeRepository)
    {
        _bookingDraftService = bookingDraftService ?? throw new ArgumentNullException(nameof(bookingDraftService));
        _availabilityService = availabilityService ?? throw new ArgumentNullException(nameof(availabilityService));
        _pricingService = pricingService ?? throw new ArgumentNullException(nameof(pricingService));
        _bookingService = bookingService ?? throw new ArgumentNullException(nameof(bookingService));
        _clientRepository = clientRepository ?? throw new ArgumentNullException(nameof(clientRepository));
        _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
        _equipmentRepository = equipmentRepository ?? throw new ArgumentNullException(nameof(equipmentRepository));
        _studioSpaceRepository = studioSpaceRepository ?? throw new ArgumentNullException(nameof(studioSpaceRepository));
        _shootTypeRepository = shootTypeRepository ?? throw new ArgumentNullException(nameof(shootTypeRepository));
    }

    public BookingDraft? Draft { get; private set; }

    public PricingService.PricingResult? Pricing { get; private set; }

    public IReadOnlyList<string> SelectedEquipmentSummary { get; private set; } = Array.Empty<string>();

    public string RoomLabel { get; private set; } = string.Empty;

    public int RequestedAssistantCount { get; private set; }

    public int? CreatedBookingId { get; private set; }

    public decimal? FinalTotal { get; private set; }

    public bool IsConfirmed => CreatedBookingId.HasValue;

    [TempData]
    public int? ConfirmedBookingId { get; set; }

    // ASP.NET Core's default CookieTempDataProvider serializer can't handle decimal/decimal?.
    // Store as string instead to avoid startup-time endpoint discovery crash.
    [TempData]
    public string? ConfirmedFinalTotal { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (ConfirmedBookingId.HasValue)
        {
            CreatedBookingId = ConfirmedBookingId;

            if (decimal.TryParse(
                    ConfirmedFinalTotal,
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var parsed))
            {
                FinalTotal = parsed;
            }
            else
            {
                FinalTotal = null;
            }

            return Page();
        }

        var draft = await _bookingDraftService.GetDraftAsync();
        if (!IsDraftComplete(draft))
        {
            return RedirectToPage("/Customer/Booking/Step1");
        }

        Draft = draft;
        await LoadReviewModelAsync(draft);

        return Page();
    }

    public async Task<IActionResult> OnPostConfirmAsync()
    {
        // Guard: if user double-submits, do not create booking again.
        if (ConfirmedBookingId.HasValue)
        {
            return RedirectToPage("/Customer/Booking/Step5");
        }

        var draft = await _bookingDraftService.GetDraftAsync();
        if (!IsDraftComplete(draft))
        {
            return RedirectToPage("/Customer/Booking/Step1");
        }

        int? clientId = await ResolveClientIdAsync();
        if (clientId is null)
        {
            return RedirectToPage("/Customer/Booking/Step1");
        }

        DateTime startUtc = DateTime.SpecifyKind(draft.StartDateTime!.Value.UtcDateTime, DateTimeKind.Utc);
        DateTime endUtc = DateTime.SpecifyKind(draft.EndDateTime!.Value.UtcDateTime, DateTimeKind.Utc);

        bool available = _availabilityService.IsStudioSpaceAvailable(draft.StudioSpaceId!.Value, startUtc, endUtc);
        if (!available)
        {
            ErrorMessage = "The studio space is no longer available for the selected time. Please choose a new time.";
            return RedirectToPage("/Customer/Booking/Step1");
        }

        var bookingAssistantsForPricing = BuildBookingAssistantsFromDraft(draft);
        var bookingEquipmentForPricing = BuildBookingEquipmentFromDraft(draft);

        Pricing = _pricingService.CalculatePrice(
            clientId.Value,
            draft.StudioSpaceId.Value,
            startUtc,
            endUtc,
            bookingAssistantsForPricing,
            bookingEquipmentForPricing);

        try
        {
            var equipmentRequests = (draft.SelectedEquipment ?? new List<BookingDraftEquipmentSelection>())
                .Where(x => x != null && x.EquipmentId > 0 && x.Quantity > 0)
                .GroupBy(x => x.EquipmentId)
                .Select(g => (EquipmentId: g.Key, Quantity: g.Last().Quantity))
                .ToList();

            // Wizard should not expose numeric shoot type IDs; pick a default shoot type.
            int shootTypeId = ResolveDefaultShootTypeId();

            // Step3 stores assistant count only (ids are cleared).
            // BookingService requires concrete assistantIds, so for wizard flow we pass none.
            WebApplication2.Domain.Entities.Booking created = _bookingService.CreateBooking(
                clientId.Value,
                shootTypeId,
                draft.StudioSpaceId.Value,
                startUtc,
                endUtc,
                assistantIds: null,
                equipmentRequests: equipmentRequests,
                notes: null);

            ConfirmedBookingId = created.Id;
            ConfirmedFinalTotal = created.TotalPrice.ToString(System.Globalization.CultureInfo.InvariantCulture);

            await _bookingDraftService.ClearDraftAsync();

            return RedirectToPage("/Customer/Booking/Step5");
        }
        catch (Exception ex)
        {
            // Surface a safe message; keep wizard draft for retry.
            ErrorMessage = $"Unable to create booking right now. {ex.Message}";
            Draft = draft;
            await LoadReviewModelAsync(draft);
            return Page();
        }
    }

    private static bool IsDraftComplete(BookingDraft? draft)
    {
        return draft?.StudioSpaceId is not null && draft.StartDateTime is not null && draft.EndDateTime is not null;
    }

    private async Task LoadReviewModelAsync(BookingDraft draft)
    {
        RoomLabel = BuildRoomLabel(draft.StudioSpaceId);

        int? clientId = await ResolveClientIdAsync();
        if (clientId is null)
        {
            Pricing = null;
            SelectedEquipmentSummary = Array.Empty<string>();
            RequestedAssistantCount = 0;
            return;
        }

        DateTime startUtc = DateTime.SpecifyKind(draft.StartDateTime!.Value.UtcDateTime, DateTimeKind.Utc);
        DateTime endUtc = DateTime.SpecifyKind(draft.EndDateTime!.Value.UtcDateTime, DateTimeKind.Utc);

        var bookingAssistantsForPricing = BuildBookingAssistantsFromDraft(draft);
        var bookingEquipmentForPricing = BuildBookingEquipmentFromDraft(draft);

        Pricing = _pricingService.CalculatePrice(
            clientId.Value,
            draft.StudioSpaceId!.Value,
            startUtc,
            endUtc,
            bookingAssistantsForPricing,
            bookingEquipmentForPricing);

        RequestedAssistantCount = Math.Max(0, draft.SelectedAssistantCount ?? (draft.SelectedAssistantIds?.Count ?? 0));
        SelectedEquipmentSummary = BuildEquipmentSummary(draft);
    }

    private async Task<int?> ResolveClientIdAsync()
    {
        // UI must bind client identity from authenticated user; customers never enter ClientId.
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

    private int ResolveDefaultShootTypeId()
    {
        var shootTypes = _shootTypeRepository.GetAll();
        var active = shootTypes
            .Where(st => st != null)
            .OrderBy(st => st.Id)
            .FirstOrDefault();

        if (active == null || active.Id <= 0)
        {
            throw new InvalidOperationException("No shoot types are configured.");
        }

        return active.Id;
    }

    private static List<BookingAssistant> BuildBookingAssistantsFromDraft(BookingDraft draft)
    {
        int count = Math.Max(0, draft.SelectedAssistantCount ?? (draft.SelectedAssistantIds?.Count ?? 0));
        if (count == 0)
        {
            return new List<BookingAssistant>();
        }

        decimal hours = (decimal)(draft.EndDateTime!.Value - draft.StartDateTime!.Value).TotalHours;
        if (hours < 0m) hours = 0m;

        var result = new List<BookingAssistant>(count);
        for (int i = 0; i < count; i++)
        {
            result.Add(new BookingAssistant
            {
                AssistantId = 0,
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

    private IReadOnlyList<string> BuildEquipmentSummary(BookingDraft draft)
    {
        var result = new List<string>();

        foreach (var sel in (draft.SelectedEquipment ?? new List<BookingDraftEquipmentSelection>()).Where(x => x.Quantity > 0))
        {
            var eq = _equipmentRepository.GetById(sel.EquipmentId);
            string label = eq == null
                ? $"Equipment #{sel.EquipmentId} x{sel.Quantity}"
                : $"{eq.Name} x{sel.Quantity}";

            result.Add(label);
        }

        return result;
    }

    private string BuildRoomLabel(int? studioSpaceId)
    {
        if (studioSpaceId is null)
        {
            return string.Empty;
        }

        var space = _studioSpaceRepository.GetById(studioSpaceId.Value);
        if (space == null)
        {
            return $"Room #{studioSpaceId.Value}";
        }

        return string.IsNullOrWhiteSpace(space.Name) ? $"Room #{space.Id}" : space.Name;
    }
}