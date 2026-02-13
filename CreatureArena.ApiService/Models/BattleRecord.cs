namespace CreatureArena.ApiService.Models;

public class BattleRecord
{
    public int Id { get; set; }
    public int AttackerId { get; set; }
    public Creature Attacker { get; set; } = null!;
    public int DefenderId { get; set; }
    public Creature Defender { get; set; } = null!;
    public int WinnerId { get; set; }
    public int TotalRounds { get; set; }
    public DateTime FoughtAt { get; set; } = DateTime.UtcNow;
}
