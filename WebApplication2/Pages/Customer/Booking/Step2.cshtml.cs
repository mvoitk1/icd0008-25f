using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication2.BookingWizard;
using WebApplication2.Domain.Photography;

namespace WebApplication2.Pages.Customer.Booking;

[Authorize(Roles = "Customer")]
public class Step2Model : PageModel
{
    private readonly BookingDraftService _bookingDraftService;
    private readonly AvailabilityService _availabilityService;

    public Step2Model(BookingDraftService bookingDraftService, AvailabilityService availabilityService)
    {
        _bookingDraftService = bookingDraftService;
        _availabilityService = availabilityService;
    }

    public bool IsAvailable { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var draft = await _bookingDraftService.GetDraftAsync();

        if (draft?.StudioSpaceId is null || draft.StartDateTime is null || draft.EndDateTime is null)
        {
            return RedirectToPage("/Customer/Booking/Step1");
        }

        IsAvailable = _availabilityService.IsStudioSpaceAvailable(
            draft.StudioSpaceId.Value,
            draft.StartDateTime.Value.UtcDateTime,
            draft.EndDateTime.Value.UtcDateTime);

        return Page();
    }
}