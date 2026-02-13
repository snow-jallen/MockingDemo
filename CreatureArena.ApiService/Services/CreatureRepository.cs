using CreatureArena.ApiService.Data;
using CreatureArena.ApiService.Models;
using Microsoft.EntityFrameworkCore;

namespace CreatureArena.ApiService.Services;

public class CreatureRepository(ArenaDbContext db) : ICreatureRepository
{
    public async Task<Creature?> GetByIdAsync(int id) =>
        await db.Creatures.FindAsync(id);

    public async Task<List<Creature>> GetAllAsync() =>
        await db.Creatures.OrderBy(c => c.Name).ToListAsync();

    public async Task<Creature> AddAsync(Creature creature)
    {
        db.Creatures.Add(creature);
        await db.SaveChangesAsync();
        return creature;
    }

    public async Task UpdateAsync(Creature creature)
    {
        db.Creatures.Update(creature);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var creature = await db.Creatures.FindAsync(id);
        if (creature is not null)
        {
            db.Creatures.Remove(creature);
            await db.SaveChangesAsync();
        }
    }

    public async Task<bool> ExistsAsync(int id) =>
        await db.Creatures.AnyAsync(c => c.Id == id);

    public async Task<List<Creature>> GetLeaderboardAsync(int count = 10) =>
        await db.Creatures
            .Where(c => c.Wins + c.Losses > 0)
            .OrderByDescending(c => c.Wins)
            .ThenBy(c => c.Losses)
            .Take(count)
            .ToListAsync();
}
