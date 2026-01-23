namespace WebApplication2.Domain.Entities;

public class ShootType
{
    public int Id { get; set; }

    public string Name { get; set; } = default!;

    public decimal BaseRate { get; set; }

    public int DefaultDurationMinutes { get; set; }

    public string? Constraints { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CreatedByUserId { get; set; }

    public string? UpdatedByUserId { get; set; }
}