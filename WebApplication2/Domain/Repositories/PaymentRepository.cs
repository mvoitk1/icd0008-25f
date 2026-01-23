using System.Collections.Generic;
using WebApplication2.Domain.Entities;

namespace WebApplication2.Domain.Repositories;

public class PaymentRepository
{
    private readonly List<Payment> _payments = new();

    public void Add(Payment entity)
    {
        _payments.Add(entity);
    }

    public Payment? GetById(int id)
    {
        foreach (var payment in _payments)
        {
            if (payment.Id == id)
            {
                return payment;
            }
        }

        return null;
    }

    public List<Payment> GetAll()
    {
        return new List<Payment>(_payments);
    }
}