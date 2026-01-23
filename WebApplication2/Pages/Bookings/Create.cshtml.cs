using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;
using WebApplication2.Domain.Entities;
using WebApplication2.Domain.Photography;
using WebApplication2.Domain.Repositories;

namespace WebApplication2.Pages.Bookings;

[Authorize(Roles = "Employee")]
public class CreateModel : PageModel
{
    private readonly BookingService _bookingService;
    private readonly ClientRepository _clientRepository;
    private readonly ShootTypeRepository _shootTypeRepository;
    private readonly StudioSpaceRepository _studioSpaceRepository;
    private readonly ILogger<CreateModel> _logger;

    public CreateModel(
        BookingService bookingService,
        ClientRepository clientRepository,
        ShootTypeRepository shootTypeRepository,
        StudioSpaceRepository studioSpaceRepository,
        ILogger<CreateModel> logger)
    {
        _bookingService = bookingService ?? throw new ArgumentNullException(nameof(bookingService));
        _clientRepository = clientRepository ?? throw new ArgumentNullException(nameof(clientRepository));
        _shootTypeRepository = shootTypeRepository ?? throw new ArgumentNullException(nameof(shootTypeRepository));
        _studioSpaceRepository = studioSpaceRepository ?? throw new ArgumentNullException(nameof(studioSpaceRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [BindProperty]
    public CreateBookingInputModel Input { get; set; } = new();

    public SelectList ClientOptions { get; private set; } = default!;
    public SelectList ShootTypeOptions { get; private set; } = default!;
    public SelectList StudioSpaceOptions { get; private set; } = default!;

    public async Task OnGetAsync()
    {
        await LoadDropdownsAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync();
            return Page();
        }

        _logger.LogInformation("Attempting to create a booking.");

        try
        {
            _ = _bookingService.CreateBooking(
                Input.ClientId,
                Input.ShootTypeId,
                Input.StudioSpaceId,
                Input.Start,
                Input.End,
                assistantIds: new List<int>(),
                equipmentRequests: new List<(int EquipmentId, int Quantity)>(),
                notes: null);

            TempData["Success"] = "Booking created successfully.";
            return RedirectToPage("/Bookings/Index");
        }
        catch (ArgumentException ex)
        {
            _logger.LogInformation(ex, "Booking creation failed due to a domain validation error.");
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadDropdownsAsync();
            return Page();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogInformation(ex, "Booking creation failed due to a domain rule violation.");
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadDropdownsAsync();
            return Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while creating booking.");
            ModelState.AddModelError(string.Empty,
                "An unexpected error occurred while creating the booking. Please try again.");
            await LoadDropdownsAsync();
            return Page();
        }
    }

    private async Task LoadDropdownsAsync()
    {
        // Keep async boundary in UI per project conventions.
        await Task.Yield();

        var clients = _clientRepository.GetAll();
        var shootTypes = _shootTypeRepository.GetAll();
        var studioSpaces = _studioSpaceRepository.GetAll();

        ClientOptions = new SelectList(clients, "Id", "Name");
        ShootTypeOptions = new SelectList(shootTypes, "Id", "Name");
        StudioSpaceOptions = new SelectList(studioSpaces, "Id", "Name");
    }

    public class CreateBookingInputModel
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int ClientId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int ShootTypeId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int StudioSpaceId { get; set; }

        [Required]
        public DateTime Start { get; set; }

        [Required]
        public DateTime End { get; set; }
    }
}