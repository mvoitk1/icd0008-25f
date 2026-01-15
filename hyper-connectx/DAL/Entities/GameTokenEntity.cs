using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DAL.Entities;

public class GameTokenEntity
{
    [Key]
    public Guid Id { get; set; }

    [ForeignKey(nameof(Game))]
    public Guid GameId { get; set; }

    public GameEntity Game { get; set; } = default!;

    [Required]
    public GameTokenType TokenType { get; set; }

    /// <summary>
    /// Only set for <see cref="GameTokenType.Seat"/> tokens. For Admin/Spectator this is null.
    /// </summary>
    public int? SeatIndex { get; set; }

    /// <summary>
    /// SHA-256(token + per-game salt [+ optional per-token salt]) - do not store plaintext tokens.
    /// </summary>
    [Required]
    [MaxLength(32)]
    public byte[] TokenHash { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Optional per-token salt (in addition to per-game salt).
    /// </summary>
    [MaxLength(32)]
    public byte[]? TokenSalt { get; set; }

    [Required]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? RevokedAtUtc { get; set; }
}
