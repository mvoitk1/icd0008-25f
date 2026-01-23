using System.Collections.Generic;
using WebApplication2.Domain.Entities;

namespace WebApplication2.Domain.Repositories;

public class BookingEquipmentRepository
{
    private readonly List<BookingEquipment> _bookingEquipment = new();

    public void Add(BookingEquipment entity)
    {
        _bookingEquipment.Add(entity);
    }

    public BookingEquipment? GetById(int id)
    {
        foreach (var bookingEquipment in _bookingEquipment)
        {
            if (bookingEquipment.Id == id)
            {
                return bookingEquipment;
            }
        }

        return null;
    }

    public List<BookingEquipment> GetAll()
    {
        return new List<BookingEquipment>(_bookingEquipment);
    }
}