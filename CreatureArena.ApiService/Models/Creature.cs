using CreatureArena.Shared;

namespace CreatureArena.ApiService.Models;

public class Creature
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public Species Species { get; set; }
    public int Level { get; set; } = 1;
    public int HitPoints { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Speed { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public CreatureDto ToDto() => new(
        Id, Name, Species, Level,
        HitPoints, Attack, Defense, Speed,
        Wins, Losses, CreatedAt);
}
