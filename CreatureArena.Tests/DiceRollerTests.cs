using CreatureArena.ApiService.Services;

namespace CreatureArena.Tests;

/// <summary>
/// Tests for the real DiceRoller implementation.
/// This shows that some classes don't need mocking — they're simple enough
/// to test directly. This gives students contrast to understand WHEN to mock.
/// </summary>
public class DiceRollerTests
{
    private readonly DiceRoller _sut = new();

    [Fact]
    public void Roll_ReturnsValueWithinRange()
    {
        // Act & Assert: Roll 100 times and verify all results are in range
        for (var i = 0; i < 100; i++)
        {
            var result = _sut.Roll(6);
            Assert.InRange(result, 1, 6);
        }
    }

    [Fact]
    public void Roll_WithOneSide_AlwaysReturnsOne()
    {
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(1, _sut.Roll(1));
        }
    }

    [Fact]
    public void RollMultiple_ReturnsSumOfMultipleRolls()
    {
        // Act: Roll 3d6 (three six-sided dice)
        var result = _sut.RollMultiple(6, 3);

        // Assert: Result should be between 3 (all 1s) and 18 (all 6s)
        Assert.InRange(result, 3, 18);
    }

    [Fact]
    public void RollMultiple_WithZeroCount_ReturnsZero()
    {
        Assert.Equal(0, _sut.RollMultiple(6, 0));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(10)]
    [InlineData(12)]
    [InlineData(20)]
    public void Roll_SupportsDifferentDiceSizes(int sides)
    {
        // Standard D&D dice sizes
        for (var i = 0; i < 50; i++)
        {
            var result = _sut.Roll(sides);
            Assert.InRange(result, 1, sides);
        }
    }
}
