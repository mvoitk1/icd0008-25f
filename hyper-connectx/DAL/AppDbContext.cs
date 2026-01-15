using BLL;
using DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace DAL;

public class AppDbContext : DbContext
{
    public DbSet<GameConfigurationEntity> GameConfigurations { get; set; } = default!;
    public DbSet<GameEntity> Games { get; set; } = default!;
    public DbSet<MoveEntity> Moves { get; set; } = default!;
    public DbSet<GameStatusEntity> GameStatuses { get; set; } = default!;
    public DbSet<GameTokenEntity> GameTokens { get; set; } = default!;

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        foreach (var relationship in modelBuilder.Model
                     .GetEntityTypes()
                     .Where(e => !e.IsOwned())
                     .SelectMany(e => e.GetForeignKeys()))
        {
            relationship.DeleteBehavior = DeleteBehavior.Restrict;
        }

        // Ensure rowversion/concurrency token is treated as store-generated.
        // NOTE: SQLite doesn't auto-generate this column; keep it nullable to avoid NOT NULL constraint issues.
        modelBuilder.Entity<GameEntity>()
            .Property(g => g.Version)
            .IsConcurrencyToken()
            .ValueGeneratedOnAddOrUpdate();

        modelBuilder.Entity<MoveEntity>()
            .HasIndex(m => new { m.GameId, m.MoveNumber })
            .IsUnique();

        modelBuilder.Entity<MoveEntity>()
            .HasIndex(m => new { m.GameId, m.ClientMoveId })
            .IsUnique();

        modelBuilder.Entity<GameTokenEntity>()
            .HasIndex(t => new { t.GameId, t.TokenType, t.SeatIndex })
            .IsUnique();

        // Explicit relationship mapping for multiplayer capability tokens
        modelBuilder.Entity<GameTokenEntity>()
            .HasOne(t => t.Game)
            .WithMany(g => g.Tokens)
            .HasForeignKey(t => t.GameId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
