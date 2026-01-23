using System.Collections.Generic;
using WebApplication2.Domain.Entities;

namespace WebApplication2.Domain.Repositories;

public class AvailabilityBlockRepository
{
    private readonly List<AvailabilityBlock> _availabilityBlocks = new();

    public void Add(AvailabilityBlock entity)
    {
        _availabilityBlocks.Add(entity);
    }

    public AvailabilityBlock? GetById(int id)
    {
        foreach (var availabilityBlock in _availabilityBlocks)
        {
            if (availabilityBlock.Id == id)
            {
                return availabilityBlock;
            }
        }

        return null;
    }

    public List<AvailabilityBlock> GetAll()
    {
        return new List<AvailabilityBlock>(_availabilityBlocks);
    }
}