namespace WebApplication2.Domain.Entities;

public class Client
{
    public int Id { get; set; }

    public string Name { get; set; } = default!;

    public string? ContactInfo { get; set; }

    public string? Notes { get; set; }

    public string? TierStatus { get; set; }

    public decimal LifetimeSpend { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CreatedByUserId { get; set; }

    public string? UpdatedByUserId { get; set; }
}