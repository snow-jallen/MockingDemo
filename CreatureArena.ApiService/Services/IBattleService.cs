using CreatureArena.Shared;

namespace CreatureArena.ApiService.Services;

/// <summary>
/// Simulates battles between creatures. Depends on ICreatureRepository
/// for loading/updating creatures and IDiceRoller for combat rolls.
/// This is great for mocking tests because you can control dice outcomes
/// to verify exact battle behavior.
/// </summary>
public interface IBattleService
{
    Task<BattleResultDto> FightAsync(int attackerId, int defenderId);
    Task<List<BattleResultDto>> GetBattleHistoryAsync(int count = 20);
    Task<List<LeaderboardEntryDto>> GetLeaderboardAsync(int count = 10);
}
