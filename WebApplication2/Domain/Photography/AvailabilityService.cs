using System;
using System.Collections.Generic;
using WebApplication2.Domain.Entities;
using WebApplication2.Domain.Repositories;

namespace WebApplication2.Domain.Photography;

public class AvailabilityService
{
    private readonly BookingRepository _bookingRepository;
    private readonly BookingAssistantRepository _bookingAssistantRepository;

    public AvailabilityService(BookingRepository bookingRepository, BookingAssistantRepository bookingAssistantRepository)
    {
        if (bookingRepository == null) throw new ArgumentNullException(nameof(bookingRepository));
        if (bookingAssistantRepository == null) throw new ArgumentNullException(nameof(bookingAssistantRepository));

        _bookingRepository = bookingRepository;
        _bookingAssistantRepository = bookingAssistantRepository;
    }

    public bool IsStudioSpaceAvailable(int studioSpaceId, DateTime start, DateTime end)
    {
        ValidateRange(start, end);

        List<Booking> bookings = _bookingRepository.GetAll();

        foreach (var booking in bookings)
        {
            if (booking.StudioSpaceId != studioSpaceId)
            {
                continue;
            }

            if (RangesOverlap(start, end, booking.StartTime, booking.EndTime))
            {
                return false;
            }
        }

        return true;
    }

    public bool IsAssistantAvailable(int assistantId, DateTime start, DateTime end)
    {
        ValidateRange(start, end);

        List<BookingAssistant> bookingAssistants = _bookingAssistantRepository.GetAll();
        List<Booking> bookings = _bookingRepository.GetAll();

        foreach (var bookingAssistant in bookingAssistants)
        {
            if (bookingAssistant.AssistantId != assistantId)
            {
                continue;
            }

            Booking? booking = FindBookingById(bookings, bookingAssistant.BookingId);
            if (booking == null)
            {
                continue;
            }

            if (RangesOverlap(start, end, booking.StartTime, booking.EndTime))
            {
                return false;
            }
        }

        return true;
    }

    private static Booking? FindBookingById(List<Booking> bookings, int bookingId)
    {
        foreach (var booking in bookings)
        {
            if (booking.Id == bookingId)
            {
                return booking;
            }
        }

        return null;
    }

    private static bool RangesOverlap(DateTime start, DateTime end, DateTime existingStart, DateTime existingEnd)
    {
        return start < existingEnd && end > existingStart;
    }

    private static void ValidateRange(DateTime start, DateTime end)
    {
        if (end <= start)
        {
            throw new ArgumentException("End must be greater than start.", nameof(end));
        }
    }
}