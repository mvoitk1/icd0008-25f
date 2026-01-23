namespace WebApplication2.Domain.Entities;

public class BookingEquipment
{
    public int Id { get; set; }

    public int BookingId { get; set; }

    public int EquipmentId { get; set; }

    public int Quantity { get; set; }

    public decimal? RateOverride { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CreatedByUserId { get; set; }

    public string? UpdatedByUserId { get; set; }
}