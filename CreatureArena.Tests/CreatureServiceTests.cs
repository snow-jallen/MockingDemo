using CreatureArena.ApiService.Models;
using CreatureArena.ApiService.Services;
using CreatureArena.Shared;
using NSubstitute;

namespace CreatureArena.Tests;

/// <summary>
/// Demonstrates mocking ICreatureRepository and IDiceRoller to test
/// CreatureService business logic in isolation — no database needed!
/// </summary>
public class CreatureServiceTests
{
    // Create mock instances of our dependencies using NSubstitute.
    // Substitute.For<T>() creates a fake implementation of any interface.
    private readonly ICreatureRepository _mockRepo = Substitute.For<ICreatureRepository>();
    private readonly IDiceRoller _mockDice = Substitute.For<IDiceRoller>();
    private readonly CreatureService _sut; // "System Under Test"

    public CreatureServiceTests()
    {
        // Inject the mocks into the real service — this is the core mocking pattern!
        _sut = new CreatureService(_mockRepo, _mockDice);
    }

    // ────────────────────────────────────────────────────────────
    // Basic mocking: control return values with .Returns()
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateCreature_RollsDiceForStats_AndSavesToRepository()
    {
        // Arrange: Configure the mock dice roller to return predictable values.
        // RollMultiple(6, 3) is called for HP, RollMultiple(6, 2) for ATK/DEF/SPD.
        _mockDice.RollMultiple(6, 3).Returns(10);  // HP roll
        _mockDice.RollMultiple(6, 2).Returns(7, 8, 6); // ATK, DEF, SPD rolls (sequential returns!)

        // Make the repo return the creature with an ID assigned (simulating DB save)
        _mockRepo.AddAsync(Arg.Any<Creature>()).Returns(callInfo =>
        {
            var c = callInfo.Arg<Creature>();
            c.Id = 42; // Simulate database assigning an ID
            return c;
        });

        // Act
        var result = await _sut.CreateCreatureAsync("Flameclaw", Species.Dragon);

        // Assert: Dragon modifiers are (HP:4, ATK:3, DEF:2, SPD:1)
        Assert.Equal("Flameclaw", result.Name);
        Assert.Equal(Species.Dragon, result.Species);
        Assert.Equal(1, result.Level);
        Assert.Equal(10 + 10 + 4, result.HitPoints);  // roll(10) + base(10) + dragon HP mod(4)
        Assert.Equal(7 + 3, result.Attack);              // roll(7) + dragon ATK mod(3)
        Assert.Equal(8 + 2, result.Defense);              // roll(8) + dragon DEF mod(2)
        Assert.Equal(6 + 1, result.Speed);                // roll(6) + dragon SPD mod(1)
        Assert.Equal(42, result.Id);
    }

    [Fact]
    public async Task CreateCreature_AppliesSpeciesModifiersCorrectly_ForGolem()
    {
        // Arrange: Golem has modifiers (HP:4, ATK:2, DEF:5, SPD:-1)
        _mockDice.RollMultiple(6, 3).Returns(12);
        _mockDice.RollMultiple(6, 2).Returns(7, 7, 7);
        _mockRepo.AddAsync(Arg.Any<Creature>()).Returns(callInfo => callInfo.Arg<Creature>());

        // Act
        var result = await _sut.CreateCreatureAsync("Stonewall", Species.Golem);

        // Assert: Golem should have high DEF and low SPD
        Assert.Equal(12 + 10 + 4, result.HitPoints);  // HP: 12 + 10 + 4 = 26
        Assert.Equal(7 + 2, result.Attack);              // ATK: 7 + 2 = 9
        Assert.Equal(7 + 5, result.Defense);              // DEF: 7 + 5 = 12
        Assert.Equal(7 + (-1), result.Speed);             // SPD: 7 + (-1) = 6
    }

    // ────────────────────────────────────────────────────────────
    // Verifying method calls with Received()
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateCreature_CallsRepositoryAddExactlyOnce()
    {
        // Arrange
        _mockDice.RollMultiple(Arg.Any<int>(), Arg.Any<int>()).Returns(10);
        _mockRepo.AddAsync(Arg.Any<Creature>()).Returns(callInfo => callInfo.Arg<Creature>());

        // Act
        await _sut.CreateCreatureAsync("TestCreature", Species.Phoenix);

        // Assert: Verify the repository's Add method was called exactly once.
        // This is how you verify side effects with NSubstitute!
        await _mockRepo.Received(1).AddAsync(Arg.Is<Creature>(c =>
            c.Name == "TestCreature" && c.Species == Species.Phoenix));
    }

    // ────────────────────────────────────────────────────────────
    // Testing null/not-found scenarios
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetCreature_ReturnsNull_WhenCreatureDoesNotExist()
    {
        // Arrange: Mock the repo to return null for ID 999
        _mockRepo.GetByIdAsync(999).Returns((Creature?)null);

        // Act
        var result = await _sut.GetCreatureAsync(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetCreature_ReturnsCreature_WhenItExists()
    {
        // Arrange
        var expected = new Creature { Id = 1, Name = "Sparky", Species = Species.Phoenix, HitPoints = 25 };
        _mockRepo.GetByIdAsync(1).Returns(expected);

        // Act
        var result = await _sut.GetCreatureAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Sparky", result.Name);
    }

    // ────────────────────────────────────────────────────────────
    // Testing business logic that modifies state
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task LevelUp_IncreasesLevelAndStats()
    {
        // Arrange: Start with a level 1 creature
        var creature = new Creature
        {
            Id = 1, Name = "Growler", Species = Species.Dragon,
            Level = 1, HitPoints = 20, Attack = 10, Defense = 8, Speed = 5
        };
        _mockRepo.GetByIdAsync(1).Returns(creature);

        // Mock the dice rolls for level-up stat increases
        _mockDice.Roll(6).Returns(4); // HP boost roll
        _mockDice.Roll(4).Returns(2, 3); // ATK roll, DEF roll (sequential!)
        _mockDice.Roll(3).Returns(1); // SPD roll

        // Act
        var result = await _sut.LevelUpAsync(1);

        // Assert
        Assert.Equal(2, result.Level);
        Assert.Equal(20 + 4 + 2, result.HitPoints);  // old HP + d6(4) + 2
        Assert.Equal(10 + 2, result.Attack);            // old ATK + d4(2)
        Assert.Equal(8 + 3, result.Defense);             // old DEF + d4(3)
        Assert.Equal(5 + 1, result.Speed);               // old SPD + d3(1)

        // Verify the updated creature was saved
        await _mockRepo.Received(1).UpdateAsync(creature);
    }

    // ────────────────────────────────────────────────────────────
    // Testing exception scenarios
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task LevelUp_ThrowsException_WhenCreatureNotFound()
    {
        // Arrange
        _mockRepo.GetByIdAsync(999).Returns((Creature?)null);

        // Act & Assert: Use Assert.ThrowsAsync to verify exceptions
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.LevelUpAsync(999));

        Assert.Contains("999", ex.Message);
        Assert.Contains("not found", ex.Message);
    }

    [Fact]
    public async Task DeleteCreature_ThrowsException_WhenCreatureDoesNotExist()
    {
        // Arrange
        _mockRepo.ExistsAsync(999).Returns(false);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.DeleteCreatureAsync(999));

        // Verify Delete was never called since the creature doesn't exist
        await _mockRepo.DidNotReceive().DeleteAsync(Arg.Any<int>());
    }

    [Fact]
    public async Task DeleteCreature_CallsRepository_WhenCreatureExists()
    {
        // Arrange
        _mockRepo.ExistsAsync(5).Returns(true);

        // Act
        await _sut.DeleteCreatureAsync(5);

        // Assert: Verify the repository Delete was called with the correct ID
        await _mockRepo.Received(1).DeleteAsync(5);
    }

    // ────────────────────────────────────────────────────────────
    // Using Arg.Any<T>() for flexible argument matching
    // ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllCreatures_DelegatesToRepository()
    {
        // Arrange
        var creatures = new List<Creature>
        {
            new() { Id = 1, Name = "Alpha", Species = Species.Dragon },
            new() { Id = 2, Name = "Beta", Species = Species.Griffin },
        };
        _mockRepo.GetAllAsync().Returns(creatures);

        // Act
        var result = await _sut.GetAllCreaturesAsync();

        // Assert
        Assert.Equal(2, result.Count);
        await _mockRepo.Received(1).GetAllAsync();
    }
}
