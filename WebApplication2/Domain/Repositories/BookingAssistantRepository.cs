using System.Collections.Generic;
using WebApplication2.Domain.Entities;

namespace WebApplication2.Domain.Repositories;

public class BookingAssistantRepository
{
    private readonly List<BookingAssistant> _bookingAssistants = new();

    public void Add(BookingAssistant entity)
    {
        _bookingAssistants.Add(entity);
    }

    public BookingAssistant? GetById(int id)
    {
        foreach (var bookingAssistant in _bookingAssistants)
        {
            if (bookingAssistant.Id == id)
            {
                return bookingAssistant;
            }
        }

        return null;
    }

    public List<BookingAssistant> GetAll()
    {
        return new List<BookingAssistant>(_bookingAssistants);
    }
}