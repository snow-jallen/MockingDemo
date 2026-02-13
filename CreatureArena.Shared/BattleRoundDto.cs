namespace CreatureArena.Shared;

public record BattleRoundDto(
    int RoundNumber,
    string AttackerName,
    int DamageDealt,
    string DefenderName,
    int DefenderHpRemaining,
    string Description);
