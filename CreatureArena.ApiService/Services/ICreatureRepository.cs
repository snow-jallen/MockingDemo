using CreatureArena.ApiService.Models;

namespace CreatureArena.ApiService.Services;

/// <summary>
/// Data access layer for creatures. Mocking this interface lets you test
/// service logic without needing a real database.
/// </summary>
public interface ICreatureRepository
{
    Task<Creature?> GetByIdAsync(int id);
    Task<List<Creature>> GetAllAsync();
    Task<Creature> AddAsync(Creature creature);
    Task UpdateAsync(Creature creature);
    Task DeleteAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task<List<Creature>> GetLeaderboardAsync(int count = 10);
}
