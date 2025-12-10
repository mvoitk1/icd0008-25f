namespace BLL;

public static class DefaultGameConfigs
{
    public static readonly GameConfiguration Classic = new()
    {
        Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Name = "Classic 6x7",
        BoardWidth = 7,
        BoardHeight = 6,
        WinCondition = 4,
        WrapAround = false
    };
}