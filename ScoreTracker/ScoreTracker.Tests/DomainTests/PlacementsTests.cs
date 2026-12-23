using System.Linq;
using ScoreTracker.Domain.Services;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PlacementsTests
{
    [Fact]
    [Trait("Verifies", "BOARDS-003")]
    public void TheHighestIsFirstTheTiedShareAPlaceInTheOrderTheyCameAndTheNextSkips()
    {
        var players = new[] { ("PlayerEight", 700.0), ("PlayerSix", 800.0), ("PlayerFive", 900.0), ("PlayerSeven", 800.0) };

        var placed = Placements.Olympic(players, p => p.Item2).Select(p => (p.Place, p.Item.Item1)).ToArray();

        Assert.Equal(new[] { (1, "PlayerFive"), (2, "PlayerSix"), (2, "PlayerSeven"), (4, "PlayerEight") }, placed);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-003")]
    public void NobodyMakesNoPlaces()
    {
        Assert.Empty(Placements.Olympic(System.Array.Empty<int>(), i => i));
    }
}
