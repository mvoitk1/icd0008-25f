namespace WebApplication2.Domain.Entities;

public class AvailabilityBlock
{
    public int Id { get; set; }

    public int? StudioSpaceId { get; set; }

    public int? EquipmentId { get; set; }

    public int? AssistantId { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CreatedByUserId { get; set; }

    public string? UpdatedByUserId { get; set; }
}