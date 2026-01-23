namespace WebApplication2.Domain.Entities;

public class MaintenanceRecord
{
    public int Id { get; set; }

    public int EquipmentId { get; set; }

    public DateTime PerformedAt { get; set; }

    public string? Notes { get; set; }

    public decimal? Cost { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CreatedByUserId { get; set; }

    public string? UpdatedByUserId { get; set; }
}