using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using WebApplication2.Domain.Entities;
using WebApplication2.Domain.Repositories;

namespace WebApplication2.Pages.Bookings;

[Authorize(Roles = "Customer,Employee")]
public class IndexModel : PageModel
{
    private readonly BookingRepository _bookingRepository;
    private readonly ILogger<IndexModel>? _logger;

    public IndexModel(BookingRepository bookingRepository, ILogger<IndexModel>? logger = null)
    {
        _bookingRepository = bookingRepository;
        _logger = logger;
    }

    public IReadOnlyList<Booking> Bookings { get; private set; } = Array.Empty<Booking>();

    public async Task OnGetAsync()
    {
        try
        {
            // Keep async boundary in UI per project conventions.
            await Task.Yield();

            Bookings = _bookingRepository.GetAll();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to load bookings list.");
            TempData["Error"] = "Unable to load bookings right now. Please try again later.";
            Bookings = Array.Empty<Booking>();
        }
    }
}