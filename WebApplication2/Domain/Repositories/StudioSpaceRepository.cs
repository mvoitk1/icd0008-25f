using System.Collections.Generic;
using WebApplication2.Domain.Entities;

namespace WebApplication2.Domain.Repositories;

public class StudioSpaceRepository
{
    private readonly List<StudioSpace> _studioSpaces = new();

    public int Count()
    {
        return _studioSpaces.Count;
    }

    public void Add(StudioSpace entity)
    {
        _studioSpaces.Add(entity);
    }

    public StudioSpace? GetById(int id)
    {
        foreach (var studioSpace in _studioSpaces)
        {
            if (studioSpace.Id == id)
            {
                return studioSpace;
            }
        }

        return null;
    }

    public List<StudioSpace> GetAll()
    {
        return new List<StudioSpace>(_studioSpaces);
    }
}