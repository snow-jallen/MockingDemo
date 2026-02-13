using CreatureArena.ApiService.Models;
using CreatureArena.Shared;

namespace CreatureArena.ApiService.Services;

/// <summary>
/// Business logic for creature management. Depends on ICreatureRepository
/// and IDiceRoller, both of which can be mocked in tests.
/// </summary>
public interface ICreatureService
{
    Task<Creature> CreateCreatureAsync(string name, Species species);
    Task<Creature?> GetCreatureAsync(int id);
    Task<List<Creature>> GetAllCreaturesAsync();
    Task<Creature> LevelUpAsync(int creatureId);
    Task DeleteCreatureAsync(int id);
}
