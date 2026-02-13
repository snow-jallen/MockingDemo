using CreatureArena.ApiService.Models;
using CreatureArena.Shared;

namespace CreatureArena.ApiService.Services;

public class CreatureService(ICreatureRepository repository, IDiceRoller dice) : ICreatureService
{
    // Each species has different stat tendencies: (HP bonus, ATK bonus, DEF bonus, SPD bonus)
    private static readonly Dictionary<Species, (int Hp, int Atk, int Def, int Spd)> SpeciesModifiers = new()
    {
        [Species.Dragon]   = (4, 3, 2, 1),  // Tanky and strong
        [Species.Griffin]   = (2, 2, 1, 5),  // Very fast
        [Species.Phoenix]   = (3, 4, 1, 2),  // High attack
        [Species.Kraken]    = (5, 2, 3, 0),  // Very tanky
        [Species.Unicorn]   = (3, 1, 3, 3),  // Balanced and fast
        [Species.Golem]     = (4, 2, 5, -1), // Extreme defense, slow
        [Species.Basilisk]  = (2, 5, 1, 2),  // Glass cannon
        [Species.Hydra]     = (5, 3, 2, 0),  // High HP and attack
    };

    public async Task<Creature> CreateCreatureAsync(string name, Species species)
    {
        var mods = SpeciesModifiers[species];

        var creature = new Creature
        {
            Name = name,
            Species = species,
            Level = 1,
            HitPoints = dice.RollMultiple(6, 3) + 10 + mods.Hp,
            Attack = dice.RollMultiple(6, 2) + mods.Atk,
            Defense = dice.RollMultiple(6, 2) + mods.Def,
            Speed = dice.RollMultiple(6, 2) + mods.Spd,
        };

        return await repository.AddAsync(creature);
    }

    public async Task<Creature?> GetCreatureAsync(int id) =>
        await repository.GetByIdAsync(id);

    public async Task<List<Creature>> GetAllCreaturesAsync() =>
        await repository.GetAllAsync();

    public async Task<Creature> LevelUpAsync(int creatureId)
    {
        var creature = await repository.GetByIdAsync(creatureId)
            ?? throw new InvalidOperationException($"Creature {creatureId} not found.");

        creature.Level++;
        creature.HitPoints += dice.Roll(6) + 2;
        creature.Attack += dice.Roll(4);
        creature.Defense += dice.Roll(4);
        creature.Speed += dice.Roll(3);

        await repository.UpdateAsync(creature);
        return creature;
    }

    public async Task DeleteCreatureAsync(int id)
    {
        if (!await repository.ExistsAsync(id))
            throw new InvalidOperationException($"Creature {id} not found.");

        await repository.DeleteAsync(id);
    }
}
