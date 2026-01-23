using System.Collections.Generic;
using WebApplication2.Domain.Entities;

namespace WebApplication2.Domain.Repositories;

public class EquipmentRepository
{
    private readonly List<Equipment> _equipment = new();

    public int Count()
    {
        return _equipment.Count;
    }

    public void Add(Equipment entity)
    {
        _equipment.Add(entity);
    }

    public Equipment? GetById(int id)
    {
        foreach (var equipment in _equipment)
        {
            if (equipment.Id == id)
            {
                return equipment;
            }
        }

        return null;
    }

    public List<Equipment> GetAll()
    {
        return new List<Equipment>(_equipment);
    }
}