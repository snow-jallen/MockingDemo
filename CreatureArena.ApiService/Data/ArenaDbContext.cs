using CreatureArena.ApiService.Models;
using Microsoft.EntityFrameworkCore;

namespace CreatureArena.ApiService.Data;

public class ArenaDbContext(DbContextOptions<ArenaDbContext> options) : DbContext(options)
{
    public DbSet<Creature> Creatures => Set<Creature>();
    public DbSet<BattleRecord> BattleRecords => Set<BattleRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Creature>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).HasMaxLength(50).IsRequired();
            entity.Property(c => c.Species).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<BattleRecord>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.HasOne(b => b.Attacker).WithMany().HasForeignKey(b => b.AttackerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(b => b.Defender).WithMany().HasForeignKey(b => b.DefenderId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
