using System.ComponentModel.DataAnnotations;
using BLL;

namespace DAL.Entities;

public class GameConfigurationEntity : BaseEntity
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = default!;

    [Range(3, 20)]
    public int BoardWidth { get; set; }

    [Range(3, 20)]
    public int BoardHeight { get; set; }

    [Range(3, 10)]
    public int WinCondition { get; set; }

    [Required]
    public bool WrapAround { get; set; }

    public ICollection<GameEntity> Games { get; set; } = new List<GameEntity>();
}