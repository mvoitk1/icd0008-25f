namespace WebApplication2.Domain.Entities;

public class Equipment
{
    public int Id { get; set; }

    public string Name { get; set; } = default!;

    public decimal HourlyRate { get; set; }

    public decimal? DayRate { get; set; }

    public bool RequiresTraining { get; set; }

    public int UsageCount { get; set; }

    public int? MaintenanceThreshold { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CreatedByUserId { get; set; }

    public string? UpdatedByUserId { get; set; }
}