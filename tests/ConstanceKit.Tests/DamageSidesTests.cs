using Xunit;

namespace ConstanceKit.Tests;

public class DamageSidesTests
{
    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    [InlineData(false, false, false)]
    public void IsPlayerSide_IsTrueForPlayerOrPlayerOwner(bool attackerIsPlayer, bool ownerIsPlayer, bool expected)
    {
        Assert.Equal(expected, DamageSides.IsPlayerSide(attackerIsPlayer, ownerIsPlayer));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void IsSelfInflicted_IsTrueOnlyWhenBothSidesArePlayer(bool sourceIsPlayerSide, bool targetIsPlayer, bool expected)
    {
        Assert.Equal(expected, DamageSides.IsSelfInflicted(sourceIsPlayerSide, targetIsPlayer));
    }
}
