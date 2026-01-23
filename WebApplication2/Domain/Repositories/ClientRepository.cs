using System.Collections.Generic;
using WebApplication2.Domain.Entities;

namespace WebApplication2.Domain.Repositories;

public class ClientRepository
{
    private readonly List<Client> _clients = new();

    public void Add(Client entity)
    {
        _clients.Add(entity);
    }

    public Client? GetById(int id)
    {
        foreach (var client in _clients)
        {
            if (client.Id == id)
            {
                return client;
            }
        }

        return null;
    }

    public List<Client> GetAll()
    {
        return new List<Client>(_clients);
    }
}