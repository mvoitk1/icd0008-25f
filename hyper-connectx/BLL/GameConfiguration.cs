namespace BLL;

public class GameConfiguration : BaseEntity
{
    public Guid Id { get; set; } 
    public string Name { get; set; } = default!;
    public int BoardWidth { get; set; }
    public int BoardHeight { get; set; }
    public int WinCondition { get; set; }
    public bool WrapAround { get; set; }
}