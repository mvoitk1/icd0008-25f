using System.ComponentModel.DataAnnotations;

namespace DAL.Entities;

public class GameStatusEntity
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = default!;

    public ICollection<GameEntity> Games { get; set; } = new List<GameEntity>();
}