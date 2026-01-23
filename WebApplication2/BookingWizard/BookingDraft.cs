namespace WebApplication2.BookingWizard;

public sealed class BookingDraft
{
    public int? StudioSpaceId { get; set; }

    public DateTimeOffset? StartDateTime { get; set; }

    public DateTimeOffset? EndDateTime { get; set; }

    public List<BookingDraftEquipmentSelection> SelectedEquipment { get; set; } = new();

    public List<int> SelectedAssistantIds { get; set; } = new();

    public int? SelectedAssistantCount { get; set; }
}

public sealed class BookingDraftEquipmentSelection
{
    public int EquipmentId { get; set; }

    public int Quantity { get; set; }
}
