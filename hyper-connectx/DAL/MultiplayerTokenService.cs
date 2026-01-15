using System.Security.Cryptography;
using DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace DAL;

public static class MultiplayerTokenService
{
    public static string GenerateToken(int byteLen = 32)
    {
        var bytes = RandomNumberGenerator.GetBytes(byteLen);
        return Convert.ToHexString(bytes);
    }

    public static byte[] HashToken(string token)
    {
        var bytes = Convert.FromHexString(token);
        return SHA256.HashData(bytes);
    }

    public static bool ConstantTimeEquals(byte[] a, byte[] b)
    {
        return CryptographicOperations.FixedTimeEquals(a, b);
    }

    public static (string seat1Token, string seat2Token) EnsureSeatTokensForNewGame(
        AppDbContext db,
        GameEntity game)
    {
        // Generate plaintext tokens (returned to caller to build join links).
        var t1 = GenerateToken();
        var t2 = GenerateToken();

        var token1 = new GameTokenEntity
        {
            Id = Guid.NewGuid(),
            GameId = game.Id,
            TokenType = GameTokenType.Seat,
            SeatIndex = 0,
            TokenHash = HashToken(t1),
            CreatedAtUtc = DateTime.UtcNow
        };

        var token2 = new GameTokenEntity
        {
            Id = Guid.NewGuid(),
            GameId = game.Id,
            TokenType = GameTokenType.Seat,
            SeatIndex = 1,
            TokenHash = HashToken(t2),
            CreatedAtUtc = DateTime.UtcNow
        };

        // Explicitly add as new rows to avoid EF accidentally treating them as Modified.
        db.GameTokens.AddRange(token1, token2);

        return (t1, t2);
    }

    public static async Task<bool> ValidateSeatTokenAsync(AppDbContext db, Guid gameId, string token, CancellationToken ct = default)
    {
        return (await ResolveSeatIndexAsync(db, gameId, token, ct)) is not null;
    }

    public static async Task<int?> ResolveSeatIndexAsync(AppDbContext db, Guid gameId, string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;

        byte[] tokenHash;
        try
        {
            tokenHash = HashToken(token.Trim());
        }
        catch
        {
            return null;
        }

        var matches = await db.GameTokens
            .AsNoTracking()
            .Where(t => t.GameId == gameId && t.TokenType == GameTokenType.Seat && t.RevokedAtUtc == null)
            .Select(t => new { t.SeatIndex, t.TokenHash })
            .ToListAsync(ct);

        // constant-time compare each candidate
        foreach (var m in matches)
        {
            if (m.TokenHash.Length == tokenHash.Length && ConstantTimeEquals(m.TokenHash, tokenHash))
            {
                return m.SeatIndex;
            }
        }

        return null;
    }
}
