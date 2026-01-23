namespace WebApplication2.Domain.Entities;

public class Assistant
{
    public int Id { get; set; }

    public string Name { get; set; } = default!;

    public decimal HourlyCost { get; set; }

    public string? Skills { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CreatedByUserId { get; set; }

    public string? UpdatedByUserId { get; set; }
}