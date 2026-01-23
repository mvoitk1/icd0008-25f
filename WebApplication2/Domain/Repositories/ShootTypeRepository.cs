using System.Collections.Generic;
using WebApplication2.Domain.Entities;

namespace WebApplication2.Domain.Repositories;

public class ShootTypeRepository
{
    private readonly List<ShootType> _shootTypes = new();

    public int Count()
    {
        return _shootTypes.Count;
    }

    public void Add(ShootType entity)
    {
        _shootTypes.Add(entity);
    }

    public ShootType? GetById(int id)
    {
        foreach (var shootType in _shootTypes)
        {
            if (shootType.Id == id)
            {
                return shootType;
            }
        }

        return null;
    }

    public List<ShootType> GetAll()
    {
        return new List<ShootType>(_shootTypes);
    }
}