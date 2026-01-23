using System.Collections.Generic;
using WebApplication2.Domain.Entities;

namespace WebApplication2.Domain.Repositories;

public class AssistantRepository
{
    private readonly List<Assistant> _assistants = new();

    public int Count()
    {
        return _assistants.Count;
    }

    public void Add(Assistant entity)
    {
        _assistants.Add(entity);
    }

    public Assistant? GetById(int id)
    {
        foreach (var assistant in _assistants)
        {
            if (assistant.Id == id)
            {
                return assistant;
            }
        }

        return null;
    }

    public List<Assistant> GetAll()
    {
        return new List<Assistant>(_assistants);
    }
}