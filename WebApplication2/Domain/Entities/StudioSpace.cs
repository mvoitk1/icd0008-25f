namespace WebApplication2.Domain.Entities;

public class StudioSpace
{
    public int Id { get; set; }

    public string Name { get; set; } = default!;

    public int Capacity { get; set; }

    public string? Attributes { get; set; }

    public decimal HourlyRate { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CreatedByUserId { get; set; }

    public string? UpdatedByUserId { get; set; }
}