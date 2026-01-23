using System.Collections.Generic;
using WebApplication2.Domain.Entities;

namespace WebApplication2.Domain.Repositories;

public class BookingRepository
{
    private readonly List<Booking> _bookings = new();

    public void Add(Booking entity)
    {
        _bookings.Add(entity);
    }

    public Booking? GetById(int id)
    {
        foreach (var booking in _bookings)
        {
            if (booking.Id == id)
            {
                return booking;
            }
        }

        return null;
    }

    public List<Booking> GetAll()
    {
        return new List<Booking>(_bookings);
    }
}