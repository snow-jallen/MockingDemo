namespace CreatureArena.Shared;

public record BattleResultDto(
    int Id,
    CreatureDto Attacker,
    CreatureDto Defender,
    string WinnerName,
    int TotalRounds,
    List<BattleRoundDto> Rounds,
    DateTime FoughtAt);
