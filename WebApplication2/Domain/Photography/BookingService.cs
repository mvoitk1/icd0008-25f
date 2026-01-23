using System;
using System.Collections.Generic;
using WebApplication2.Domain.Entities;
using WebApplication2.Domain.Repositories;

namespace WebApplication2.Domain.Photography;

public class BookingService
{
    private readonly BookingRepository _bookingRepository;
    private readonly BookingAssistantRepository _bookingAssistantRepository;
    private readonly BookingEquipmentRepository _bookingEquipmentRepository;
    private readonly ClientRepository _clientRepository;
    private readonly StudioSpaceRepository _studioSpaceRepository;
    private readonly ShootTypeRepository _shootTypeRepository;
    private readonly AssistantRepository _assistantRepository;
    private readonly EquipmentRepository _equipmentRepository;
    private readonly AvailabilityService _availabilityService;
    private readonly AssistantMatchingService _assistantMatchingService;
    private readonly PricingService _pricingService;

    public BookingService(
        BookingRepository bookingRepository,
        BookingAssistantRepository bookingAssistantRepository,
        BookingEquipmentRepository bookingEquipmentRepository,
        ClientRepository clientRepository,
        StudioSpaceRepository studioSpaceRepository,
        ShootTypeRepository shootTypeRepository,
        AssistantRepository assistantRepository,
        EquipmentRepository equipmentRepository,
        AvailabilityService availabilityService,
        AssistantMatchingService assistantMatchingService,
        PricingService pricingService)
    {
        _bookingRepository = bookingRepository ?? throw new ArgumentNullException(nameof(bookingRepository));
        _bookingAssistantRepository = bookingAssistantRepository ?? throw new ArgumentNullException(nameof(bookingAssistantRepository));
        _bookingEquipmentRepository = bookingEquipmentRepository ?? throw new ArgumentNullException(nameof(bookingEquipmentRepository));
        _clientRepository = clientRepository ?? throw new ArgumentNullException(nameof(clientRepository));
        _studioSpaceRepository = studioSpaceRepository ?? throw new ArgumentNullException(nameof(studioSpaceRepository));
        _shootTypeRepository = shootTypeRepository ?? throw new ArgumentNullException(nameof(shootTypeRepository));
        _assistantRepository = assistantRepository ?? throw new ArgumentNullException(nameof(assistantRepository));
        _equipmentRepository = equipmentRepository ?? throw new ArgumentNullException(nameof(equipmentRepository));
        _availabilityService = availabilityService ?? throw new ArgumentNullException(nameof(availabilityService));
        _assistantMatchingService = assistantMatchingService ?? throw new ArgumentNullException(nameof(assistantMatchingService));
        _pricingService = pricingService ?? throw new ArgumentNullException(nameof(pricingService));
    }

    public Booking CreateBooking(
        int clientId,
        int shootTypeId,
        int studioSpaceId,
        DateTime start,
        DateTime end,
        List<int>? assistantIds,
        List<(int EquipmentId, int Quantity)>? equipmentRequests,
        string? notes)
    {
        if (end <= start)
        {
            throw new ArgumentException("End must be greater than start.", nameof(end));
        }

        Client client = _clientRepository.GetById(clientId) ?? throw new ArgumentException("Client not found.", nameof(clientId));
        if (!client.IsActive)
        {
            throw new InvalidOperationException("Client is not active.");
        }

        _ = _shootTypeRepository.GetById(shootTypeId) ?? throw new ArgumentException("Shoot type not found.", nameof(shootTypeId));
        _ = _studioSpaceRepository.GetById(studioSpaceId) ?? throw new ArgumentException("Studio space not found.", nameof(studioSpaceId));

        if (!_availabilityService.IsStudioSpaceAvailable(studioSpaceId, start, end))
        {
            throw new InvalidOperationException("Studio space is not available for the requested time range.");
        }

        var bookingAssistants = BuildBookingAssistants(shootTypeId, start, end, assistantIds);
        var bookingEquipment = BuildBookingEquipment(equipmentRequests);

        PricingService.PricingResult pricing = _pricingService.CalculatePrice(
            clientId,
            studioSpaceId,
            start,
            end,
            bookingAssistants,
            bookingEquipment);

        var booking = new Booking
        {
            ClientId = clientId,
            ShootTypeId = shootTypeId,
            StudioSpaceId = studioSpaceId,
            StartTime = start,
            EndTime = end,
            Status = "Confirmed",
            TotalPrice = pricing.FinalPrice,
            Notes = notes,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _bookingRepository.Add(booking);

        foreach (var ba in bookingAssistants)
        {
            ba.BookingId = booking.Id;
            ba.CreatedAt = DateTime.UtcNow;
            ba.UpdatedAt = DateTime.UtcNow;
            _bookingAssistantRepository.Add(ba);
        }

        foreach (var be in bookingEquipment)
        {
            be.BookingId = booking.Id;
            be.CreatedAt = DateTime.UtcNow;
            be.UpdatedAt = DateTime.UtcNow;
            _bookingEquipmentRepository.Add(be);
        }

        ApplyClientSpendAndTier(client, booking.TotalPrice);

        return booking;
    }

    private List<BookingAssistant> BuildBookingAssistants(int shootTypeId, DateTime start, DateTime end, List<int>? assistantIds)
    {
        var result = new List<BookingAssistant>();

        if (assistantIds == null || assistantIds.Count == 0)
        {
            return result;
        }

        var selected = new HashSet<int>();
        foreach (var assistantId in assistantIds)
        {
            if (assistantId <= 0)
            {
                throw new ArgumentException("AssistantId must be a positive integer.", nameof(assistantIds));
            }

            if (!selected.Add(assistantId))
            {
                throw new ArgumentException("Duplicate assistantId provided.", nameof(assistantIds));
            }

            Assistant assistant = _assistantRepository.GetById(assistantId) ?? throw new ArgumentException("Assistant not found.", nameof(assistantIds));
            if (!assistant.IsActive)
            {
                throw new InvalidOperationException("Assistant is not active.");
            }

            if (!_availabilityService.IsAssistantAvailable(assistantId, start, end))
            {
                throw new InvalidOperationException("Assistant is not available for the requested time range.");
            }

            List<Assistant> matches = _assistantMatchingService.GetAvailableAssistantsForShoot(shootTypeId, start, end);
            if (!ContainsAssistantId(matches, assistantId))
            {
                throw new InvalidOperationException("Assistant does not match the shoot type requirements.");
            }

            decimal hours = (decimal)(end - start).TotalHours;
            if (hours < 0m)
            {
                hours = 0m;
            }

            result.Add(new BookingAssistant
            {
                AssistantId = assistantId,
                Hours = hours
            });
        }

        return result;
    }

    private static bool ContainsAssistantId(List<Assistant> assistants, int assistantId)
    {
        if (assistants == null || assistants.Count == 0)
        {
            return false;
        }

        foreach (var assistant in assistants)
        {
            if (assistant != null && assistant.Id == assistantId)
            {
                return true;
            }
        }

        return false;
    }

    private List<BookingEquipment> BuildBookingEquipment(List<(int EquipmentId, int Quantity)>? equipmentRequests)
    {
        var result = new List<BookingEquipment>();

        if (equipmentRequests == null || equipmentRequests.Count == 0)
        {
            return result;
        }

        var selected = new HashSet<int>();
        foreach (var req in equipmentRequests)
        {
            if (req.EquipmentId <= 0)
            {
                throw new ArgumentException("EquipmentId must be a positive integer.", nameof(equipmentRequests));
            }

            if (req.Quantity <= 0)
            {
                throw new ArgumentException("Equipment quantity must be greater than zero.", nameof(equipmentRequests));
            }

            if (!selected.Add(req.EquipmentId))
            {
                throw new ArgumentException("Duplicate equipmentId provided.", nameof(equipmentRequests));
            }

            _ = _equipmentRepository.GetById(req.EquipmentId) ?? throw new ArgumentException("Equipment not found.", nameof(equipmentRequests));

            result.Add(new BookingEquipment
            {
                EquipmentId = req.EquipmentId,
                Quantity = req.Quantity
            });
        }

        return result;
    }

    private static void ApplyClientSpendAndTier(Client client, decimal bookingTotalPrice)
    {
        if (client == null) throw new ArgumentNullException(nameof(client));

        if (bookingTotalPrice < 0m)
        {
            throw new ArgumentException("Booking total price cannot be negative.", nameof(bookingTotalPrice));
        }

        client.LifetimeSpend += bookingTotalPrice;

        string newTier;
        if (client.LifetimeSpend >= 2000m)
        {
            newTier = ClientTier.Gold.ToString();
        }
        else if (client.LifetimeSpend >= 1000m)
        {
            newTier = ClientTier.Silver.ToString();
        }
        else
        {
            newTier = ClientTier.Bronze.ToString();
        }

        client.TierStatus = newTier;
        client.UpdatedAt = DateTime.UtcNow;
    }
}