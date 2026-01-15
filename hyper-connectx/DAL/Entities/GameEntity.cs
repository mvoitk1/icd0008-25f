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

    // Persisted player types (matches existing migration: 20260115102813_AddPlayerTypesToGameEntity)
    [Required]
    public EPlayerType Player1Type { get; set; } = EPlayerType.Human;

    [Required]
    public EPlayerType Player2Type { get; set; } = EPlayerType.Human;

    /// <summary>
    /// Explicit game mode for the game (local vs remote-link multiplayer).
    /// This must be persisted and must NOT be inferred at runtime.
    /// </summary>
    [Required]
    public EGameMode GameMode { get; set; } = EGameMode.Local;

        /// <summary>
        /// Optimistic concurrency token (SQLite "rowversion" emulation).
        /// Column name must be <c>Version</c> to match existing migrations/snapshot.
        /// </summary>
        [Timestamp]
        public byte[]? Version { get; set; }

    [Required]
    public DateTime SavedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(GameStatus))]
    public int GameStatusId { get; set; }
    public GameStatusEntity GameStatus { get; set; } = default!;

    [ForeignKey(nameof(Configuration))]
    public Guid ConfigurationId { get; set; }
    public GameConfigurationEntity Configuration { get; set; } = default!;

    public ICollection<MoveEntity> Moves { get; set; } = new List<MoveEntity>();

    public ICollection<GameTokenEntity> Tokens { get; set; } = new List<GameTokenEntity>();
}