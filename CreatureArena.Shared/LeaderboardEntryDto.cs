namespace CreatureArena.Shared;

public record LeaderboardEntryDto(
    int CreatureId,
    string Name,
    Species Species,
    int Level,
    int Wins,
    int Losses,
    double WinRate);
