namespace WebApplication2.Domain.Entities;

public class BookingAssistant
{
    public int Id { get; set; }

    public int BookingId { get; set; }

    public int AssistantId { get; set; }

    public decimal Hours { get; set; }

    public string? Role { get; set; }

    public decimal? RateOverride { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CreatedByUserId { get; set; }

    public string? UpdatedByUserId { get; set; }
}