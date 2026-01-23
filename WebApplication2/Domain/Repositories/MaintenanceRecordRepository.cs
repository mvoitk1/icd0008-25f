using System.Collections.Generic;
using WebApplication2.Domain.Entities;

namespace WebApplication2.Domain.Repositories;

public class MaintenanceRecordRepository
{
    private readonly List<MaintenanceRecord> _maintenanceRecords = new();

    public void Add(MaintenanceRecord entity)
    {
        _maintenanceRecords.Add(entity);
    }

    public MaintenanceRecord? GetById(int id)
    {
        foreach (var maintenanceRecord in _maintenanceRecords)
        {
            if (maintenanceRecord.Id == id)
            {
                return maintenanceRecord;
            }
        }

        return null;
    }

    public List<MaintenanceRecord> GetAll()
    {
        return new List<MaintenanceRecord>(_maintenanceRecords);
    }
}