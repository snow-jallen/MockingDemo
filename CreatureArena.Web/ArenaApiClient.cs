using System.Net.Http.Json;
using CreatureArena.Shared;

namespace CreatureArena.Web;

public class ArenaApiClient(HttpClient http)
{
    public async Task<List<CreatureDto>> GetCreaturesAsync() =>
        await http.GetFromJsonAsync<List<CreatureDto>>("/api/creatures") ?? [];

    public async Task<CreatureDto?> GetCreatureAsync(int id) =>
        await http.GetFromJsonAsync<CreatureDto>($"/api/creatures/{id}");

    public async Task<CreatureDto> CreateCreatureAsync(CreateCreatureRequest request)
    {
        var response = await http.PostAsJsonAsync("/api/creatures", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreatureDto>())!;
    }

    public async Task<CreatureDto> LevelUpAsync(int id)
    {
        var response = await http.PostAsync($"/api/creatures/{id}/levelup", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreatureDto>())!;
    }

    public async Task DeleteCreatureAsync(int id)
    {
        var response = await http.DeleteAsync($"/api/creatures/{id}");
        response.EnsureSuccessStatusCode();
    }

    public async Task<BattleResultDto> FightAsync(BattleRequest request)
    {
        var response = await http.PostAsJsonAsync("/api/battles", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BattleResultDto>())!;
    }

    public async Task<List<BattleResultDto>> GetBattleHistoryAsync() =>
        await http.GetFromJsonAsync<List<BattleResultDto>>("/api/battles/history") ?? [];

    public async Task<List<LeaderboardEntryDto>> GetLeaderboardAsync() =>
        await http.GetFromJsonAsync<List<LeaderboardEntryDto>>("/api/leaderboard") ?? [];
}
