namespace CreatureArena.ApiService.Services;

/// <summary>
/// Abstracts random number generation so battles and stat generation
/// can be tested deterministically by mocking this interface.
/// </summary>
public interface IDiceRoller
{
    /// <summary>Rolls a single die with the given number of sides (1 to sides, inclusive).</summary>
    int Roll(int sides);

    /// <summary>Rolls multiple dice and returns the total.</summary>
    int RollMultiple(int sides, int count);
}
