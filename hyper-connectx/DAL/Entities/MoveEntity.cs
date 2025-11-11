using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BLL;

namespace DAL.Entities;

public class MoveEntity : BaseEntity
{
    [Required]
    public int MoveNumber { get; set; }

    [Required]
    public int Column { get; set; }

    [Required]
    public int Row { get; set; }

    [Required]
    public bool IsBlue { get; set; }

    [Required]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(Game))]
    public Guid GameId { get; set; }

    public GameEntity Game { get; set; } = default!;
}