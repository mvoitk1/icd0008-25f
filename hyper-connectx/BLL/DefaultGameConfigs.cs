namespace BLL;

public class DefaultGameConfigs
{
    public static readonly GameConfiguration Classic = new GameConfiguration
    {
        Name = "Classic 6x7",
        BoardWidth = 7,
        BoardHeight = 6,
        WinCondition = 4,
        WrapAround = false
    };
}