namespace CreatureArena.ApiService.Services;

public class DiceRoller : IDiceRoller
{
    public int Roll(int sides) => Random.Shared.Next(1, sides + 1);

    public int RollMultiple(int sides, int count)
    {
        var total = 0;
        for (var i = 0; i < count; i++)
            total += Roll(sides);
        return total;
    }
}
