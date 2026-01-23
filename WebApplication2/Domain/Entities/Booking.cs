namespace WebApplication2.Domain.Entities;

public class Booking
{
    public int Id { get; set; }

    public int ClientId { get; set; }

    public int ShootTypeId { get; set; }

    public int StudioSpaceId { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public string Status { get; set; } = default!;

    public decimal TotalPrice { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CreatedByUserId { get; set; }

    public string? UpdatedByUserId { get; set; }
}