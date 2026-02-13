using CreatureArena.ApiService.Data;
using CreatureArena.ApiService.Models;
using CreatureArena.ApiService.Services;
using CreatureArena.Shared;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace CreatureArena.Tests;

/// <summary>
/// Demonstrates more advanced mocking patterns with BattleService.
/// Shows how to combine mocked interfaces with a real in-memory DbContext,
/// and how to control random outcomes for deterministic battle tests.
/// </summary>
public class BattleServiceTests : IDisposable
{
    private readonly ICreatureRepository _mockRepo = Substitute.For<ICreatureRepository>();
    private readonly IDiceRoller _mockDice = Substitute.For<IDiceRoller>();
    private readonly ArenaDbContext _db;
    private readonly BattleService _sut;

    public BattleServiceTests()
    {
        // Use EF Core's in-memory database for the DbContext.
        // We mock ICreatureRepository but use a real DbContext for BattleRecord storage.
        // This shows that you can mix mocks with real dependencies!
        var options = new DbContextOptionsBuilder<ArenaDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _db = new ArenaDbContext(options);

        _sut = new BattleService(_mockRepo, _mockDice, _db);
    }

    public void Dispose() => _db.Dispose();

    // ────────────────────────────────────────────────────────────
    // Controlling randomness: the key to deterministic battle tests
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Fight_FasterCreatureAttacksFirst()
    {
        // Arrange: Dragon (speed 10) vs Golem (speed 2)
        var dragon = MakeCreature(1, "Flameclaw", Species.Dragon, hp: 50, atk: 15, def: 5, spd: 10);
        var golem = MakeCreature(2, "Stonewall", Species.Golem, hp: 30, atk: 8, def: 12, spd: 2);
        _mockRepo.GetByIdAsync(1).Returns(dragon);
        _mockRepo.GetByIdAsync(2).Returns(golem);

        // Mock dice: attack roll always hits (roll 15), damage roll = 5
        _mockDice.Roll(20).Returns(15);
        _mockDice.Roll(6).Returns(5);

        // Act
        var result = await _sut.FightAsync(1, 2);

        // Assert: Dragon should attack first (higher speed)
        Assert.Equal("Flameclaw", result.Rounds[0].AttackerName);
    }

    [Fact]
    public async Task Fight_TiedSpeed_UseDiceForInitiative()
    {
        // Arrange: Two creatures with equal speed
        var creature1 = MakeCreature(1, "Alpha", Species.Phoenix, hp: 30, atk: 10, def: 5, spd: 8);
        var creature2 = MakeCreature(2, "Beta", Species.Griffin, hp: 30, atk: 10, def: 5, spd: 8);
        _mockRepo.GetByIdAsync(1).Returns(creature1);
        _mockRepo.GetByIdAsync(2).Returns(creature2);

        // Mock: initiative roll returns 1, meaning attacker goes first
        // Roll(2) is called for initiative, Roll(20) for attacks, Roll(6) for damage
        _mockDice.Roll(2).Returns(1);  // Initiative: 1 = attacker goes first
        _mockDice.Roll(20).Returns(15); // All attacks hit
        _mockDice.Roll(6).Returns(5);   // Damage rolls

        // Act
        var result = await _sut.FightAsync(1, 2);

        // Assert: Alpha (the attacker) should go first because initiative roll was 1
        Assert.Equal("Alpha", result.Rounds[0].AttackerName);
    }

    // ────────────────────────────────────────────────────────────
    // Verifying battle outcomes with controlled dice
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Fight_HighAttackVsLowDefense_DealsSignificantDamage()
    {
        // Arrange
        var attacker = MakeCreature(1, "Glasscannon", Species.Basilisk, hp: 20, atk: 20, def: 2, spd: 12);
        var defender = MakeCreature(2, "Weakling", Species.Unicorn, hp: 15, atk: 5, def: 1, spd: 3);
        _mockRepo.GetByIdAsync(1).Returns(attacker);
        _mockRepo.GetByIdAsync(2).Returns(defender);

        // Mock: every attack hits, damage roll = 4
        _mockDice.Roll(20).Returns(18);
        _mockDice.Roll(6).Returns(4);

        // Act
        var result = await _sut.FightAsync(1, 2);

        // Assert: Glasscannon should win (high ATK vs low DEF)
        Assert.Equal("Glasscannon", result.WinnerName);
    }

    // ────────────────────────────────────────────────────────────
    // Testing validation / error cases
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Fight_ThrowsException_WhenCreatureBattlesItself()
    {
        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.FightAsync(1, 1));

        Assert.Contains("cannot battle itself", ex.Message);
    }

    [Fact]
    public async Task Fight_ThrowsException_WhenAttackerNotFound()
    {
        // Arrange
        _mockRepo.GetByIdAsync(999).Returns((Creature?)null);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.FightAsync(999, 1));

        Assert.Contains("Attacker", ex.Message);
    }

    [Fact]
    public async Task Fight_ThrowsException_WhenDefenderNotFound()
    {
        // Arrange
        _mockRepo.GetByIdAsync(1).Returns(MakeCreature(1, "Exists", Species.Dragon));
        _mockRepo.GetByIdAsync(999).Returns((Creature?)null);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.FightAsync(1, 999));

        Assert.Contains("Defender", ex.Message);
    }

    // ────────────────────────────────────────────────────────────
    // Verifying side effects: win/loss records update correctly
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Fight_UpdatesWinLossRecords()
    {
        // Arrange: Strong attacker vs weak defender for a quick fight
        var attacker = MakeCreature(1, "Champion", Species.Dragon, hp: 100, atk: 25, def: 10, spd: 15);
        var defender = MakeCreature(2, "Rookie", Species.Unicorn, hp: 10, atk: 3, def: 1, spd: 2);
        _mockRepo.GetByIdAsync(1).Returns(attacker);
        _mockRepo.GetByIdAsync(2).Returns(defender);

        _mockDice.Roll(20).Returns(15); // Always hit
        _mockDice.Roll(6).Returns(5);

        // Act
        var result = await _sut.FightAsync(1, 2);

        // Assert: Champion should win
        Assert.Equal("Champion", result.WinnerName);

        // Verify both creatures were updated in the repository
        await _mockRepo.Received().UpdateAsync(Arg.Is<Creature>(c => c.Id == 1));
        await _mockRepo.Received().UpdateAsync(Arg.Is<Creature>(c => c.Id == 2));

        // Verify win/loss counts changed
        Assert.Equal(1, attacker.Wins);
        Assert.Equal(0, attacker.Losses);
        Assert.Equal(0, defender.Wins);
        Assert.Equal(1, defender.Losses);
    }

    [Fact]
    public async Task Fight_SavesBattleRecordToDatabase()
    {
        // Arrange
        var attacker = MakeCreature(1, "Hero", Species.Phoenix, hp: 50, atk: 20, def: 8, spd: 10);
        var defender = MakeCreature(2, "Villain", Species.Basilisk, hp: 15, atk: 5, def: 2, spd: 3);
        _mockRepo.GetByIdAsync(1).Returns(attacker);
        _mockRepo.GetByIdAsync(2).Returns(defender);

        _mockDice.Roll(20).Returns(15);
        _mockDice.Roll(6).Returns(4);

        // Act
        await _sut.FightAsync(1, 2);

        // Assert: A BattleRecord should have been saved to the real in-memory DB
        var record = await _db.BattleRecords.FirstOrDefaultAsync();
        Assert.NotNull(record);
        Assert.Equal(1, record.AttackerId);
        Assert.Equal(2, record.DefenderId);
    }

    // ────────────────────────────────────────────────────────────
    // Advanced: Using Returns() with sequences for multi-round battles
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Fight_ReturnsMultipleRounds_WhenBothCreaturesAreStrong()
    {
        // Arrange: Two evenly matched creatures
        var creature1 = MakeCreature(1, "Titan", Species.Dragon, hp: 40, atk: 10, def: 8, spd: 7);
        var creature2 = MakeCreature(2, "Atlas", Species.Golem, hp: 40, atk: 10, def: 8, spd: 5);
        _mockRepo.GetByIdAsync(1).Returns(creature1);
        _mockRepo.GetByIdAsync(2).Returns(creature2);

        // Both always hit, moderate damage
        _mockDice.Roll(20).Returns(15);
        _mockDice.Roll(6).Returns(3);

        // Act
        var result = await _sut.FightAsync(1, 2);

        // Assert: Battle should take multiple rounds
        Assert.True(result.TotalRounds > 1, "Evenly matched creatures should fight multiple rounds");
        Assert.True(result.Rounds.Count > 2, "Should have multiple attack rounds");
    }

    // ────────────────────────────────────────────────────────────
    // Testing the leaderboard
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetLeaderboard_CalculatesWinRateCorrectly()
    {
        // Arrange
        var creatures = new List<Creature>
        {
            new() { Id = 1, Name = "Champ", Species = Species.Dragon, Level = 5, Wins = 8, Losses = 2 },
            new() { Id = 2, Name = "Decent", Species = Species.Griffin, Level = 3, Wins = 5, Losses = 5 },
        };
        _mockRepo.GetLeaderboardAsync(10).Returns(creatures);

        // Act
        var leaderboard = await _sut.GetLeaderboardAsync();

        // Assert
        Assert.Equal(2, leaderboard.Count);
        Assert.Equal(80.0, leaderboard[0].WinRate);  // 8/(8+2) = 80%
        Assert.Equal(50.0, leaderboard[1].WinRate);   // 5/(5+5) = 50%
    }

    // ────────────────────────────────────────────────────────────
    // Helper method
    // ────────────────────────────────────────────────────────────

    private static Creature MakeCreature(
        int id, string name, Species species,
        int hp = 30, int atk = 10, int def = 5, int spd = 5) => new()
    {
        Id = id,
        Name = name,
        Species = species,
        Level = 1,
        HitPoints = hp,
        Attack = atk,
        Defense = def,
        Speed = spd,
    };
}
