using CreatureArena.ApiService.Data;
using CreatureArena.ApiService.Models;
using CreatureArena.Shared;
using Microsoft.EntityFrameworkCore;

namespace CreatureArena.ApiService.Services;

public class BattleService(
    ICreatureRepository creatureRepo,
    IDiceRoller dice,
    ArenaDbContext db) : IBattleService
{
    private const int MaxRounds = 20;

    public async Task<BattleResultDto> FightAsync(int attackerId, int defenderId)
    {
        if (attackerId == defenderId)
            throw new InvalidOperationException("A creature cannot battle itself!");

        var attacker = await creatureRepo.GetByIdAsync(attackerId)
            ?? throw new InvalidOperationException($"Attacker (ID {attackerId}) not found.");
        var defender = await creatureRepo.GetByIdAsync(defenderId)
            ?? throw new InvalidOperationException($"Defender (ID {defenderId}) not found.");

        // Determine initiative: faster creature goes first. Tie = dice roll.
        var attackerFirst = attacker.Speed > defender.Speed
            || (attacker.Speed == defender.Speed && dice.Roll(2) == 1);

        var first = attackerFirst ? attacker : defender;
        var second = attackerFirst ? defender : attacker;

        var firstHp = first.HitPoints;
        var secondHp = second.HitPoints;
        var rounds = new List<BattleRoundDto>();

        for (var round = 1; round <= MaxRounds; round++)
        {
            // First creature attacks
            var damage = CalculateDamage(first, second);
            secondHp -= damage;
            rounds.Add(new BattleRoundDto(
                round, first.Name, damage, second.Name,
                Math.Max(0, secondHp),
                $"{first.Name} strikes {second.Name} for {damage} damage!"));

            if (secondHp <= 0) break;

            // Second creature counter-attacks
            damage = CalculateDamage(second, first);
            firstHp -= damage;
            rounds.Add(new BattleRoundDto(
                round, second.Name, damage, first.Name,
                Math.Max(0, firstHp),
                $"{second.Name} strikes {first.Name} for {damage} damage!"));

            if (firstHp <= 0) break;
        }

        // Determine winner
        Creature winner;
        if (secondHp <= 0)
            winner = first;
        else if (firstHp <= 0)
            winner = second;
        else
            winner = firstHp >= secondHp ? first : second; // Timeout: most HP wins

        // Update win/loss records
        winner.Wins++;
        var loser = winner.Id == attacker.Id ? defender : attacker;
        loser.Losses++;

        await creatureRepo.UpdateAsync(attacker);
        await creatureRepo.UpdateAsync(defender);

        // Save battle record
        var record = new BattleRecord
        {
            AttackerId = attackerId,
            DefenderId = defenderId,
            WinnerId = winner.Id,
            TotalRounds = rounds.Select(r => r.RoundNumber).DefaultIfEmpty(0).Max(),
            FoughtAt = DateTime.UtcNow
        };
        db.BattleRecords.Add(record);
        await db.SaveChangesAsync();

        return new BattleResultDto(
            record.Id,
            attacker.ToDto(),
            defender.ToDto(),
            winner.Name,
            record.TotalRounds,
            rounds,
            record.FoughtAt);
    }

    public async Task<List<BattleResultDto>> GetBattleHistoryAsync(int count = 20)
    {
        var records = await db.BattleRecords
            .Include(b => b.Attacker)
            .Include(b => b.Defender)
            .OrderByDescending(b => b.FoughtAt)
            .Take(count)
            .ToListAsync();

        return records.Select(r => new BattleResultDto(
            r.Id,
            r.Attacker.ToDto(),
            r.Defender.ToDto(),
            (r.WinnerId == r.AttackerId ? r.Attacker : r.Defender).Name,
            r.TotalRounds,
            [], // Round details not persisted for history
            r.FoughtAt)).ToList();
    }

    public async Task<List<LeaderboardEntryDto>> GetLeaderboardAsync(int count = 10)
    {
        var creatures = await creatureRepo.GetLeaderboardAsync(count);
        return creatures.Select(c => new LeaderboardEntryDto(
            c.Id, c.Name, c.Species, c.Level,
            c.Wins, c.Losses,
            c.Wins + c.Losses > 0
                ? Math.Round((double)c.Wins / (c.Wins + c.Losses) * 100, 1)
                : 0)).ToList();
    }

    private int CalculateDamage(Creature striker, Creature target)
    {
        var attackRoll = dice.Roll(20);

        // Hit check: roll + speed vs target's speed * 2
        if (attackRoll + striker.Speed < target.Speed * 2)
            return 0; // Miss!

        // Critical hit on natural 20
        var isCritical = attackRoll == 20;

        var baseDamage = dice.Roll(6) + striker.Attack;
        var damageReduction = target.Defense / 2;
        var damage = Math.Max(1, baseDamage - damageReduction);

        return isCritical ? damage * 2 : damage;
    }
}
