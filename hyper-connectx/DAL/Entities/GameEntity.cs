using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BLL;

namespace DAL.Entities;

public class GameEntity : BaseEntity
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = default!;

    [Required]
    [MaxLength(50)]
    public string Player1Name { get; set; } = default!;

    [Required]
    [MaxLength(50)]
    public string Player2Name { get; set; } = default!;

    [Required]
    public bool NextMoveByBlue { get; set; }

    [Required]
    public DateTime SavedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(GameStatus))]
    public int GameStatusId { get; set; }
    public GameStatusEntity GameStatus { get; set; } = default!;

    [ForeignKey(nameof(Configuration))]
    public Guid ConfigurationId { get; set; }
    public GameConfigurationEntity Configuration { get; set; } = default!;

    public ICollection<MoveEntity> Moves { get; set; } = new List<MoveEntity>();
}