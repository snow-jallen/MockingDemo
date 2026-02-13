namespace CreatureArena.Shared;

public record CreatureDto(
    int Id,
    string Name,
    Species Species,
    int Level,
    int HitPoints,
    int Attack,
    int Defense,
    int Speed,
    int Wins,
    int Losses,
    DateTime CreatedAt);
