namespace BLL;

public class GameConfiguration
{
    public string Name { get; set; } = "Classical 6x7";
    public int BoardWidth { get; set; } = 7;
    public int BoardHeight { get; set; } = 6;
    public int WinCondition { get; set; } = 4;
}