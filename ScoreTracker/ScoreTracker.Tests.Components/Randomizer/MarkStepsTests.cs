using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Web.Components.Randomizer;
using Xunit;
using static ScoreTracker.Randomizer.Contracts.DrawCardState;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class MarkStepsTests
{
    private readonly Chart _chart = new ChartBuilder().Build();
    private readonly Dictionary<Guid, DrawCardState> _match;
    private readonly MarkSteps _steps = new();
    private readonly Guid[] _ids = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();

    public MarkStepsTests()
    {
        _match = _ids.ToDictionary(id => id, _ => None);
    }

    private MatchCard[] Cards => _ids.Where(_match.ContainsKey).Select((id, i) => new MatchCard(id, _chart, i + 1, _match[id])).ToArray();

    [Theory]
    [InlineData(Protected, None, Protected)]
    [InlineData(Protected, Protected, None)]
    [InlineData(Protected, Vetoed, Protected)]
    [InlineData(Vetoed, None, Vetoed)]
    [InlineData(Vetoed, Vetoed, None)]
    [InlineData(Vetoed, Protected, Vetoed)]
    [Trait("Verifies", "RAND-006")]
    public void APressGivesTheMarkThatIsOnOrTakesItBack(DrawCardState mode, DrawCardState was, DrawCardState becomes)
    {
        _match[_ids[2]] = was;

        Press(2, mode);

        Assert.Equal([None, None, becomes, None, None], _match.Values);
    }

    [Fact]
    [Trait("Verifies", "RAND-006")]
    public void AProtectedChartThatWasVetoedIsProtectedAgain()
    {
        Press(0, Protected);
        Press(0, Vetoed);
        Assert.Equal(Vetoed, _match[_ids[0]]);

        Press(0, Vetoed);
        Assert.Equal(Protected, _match[_ids[0]]);

        Press(0, Protected);
        Assert.Equal(None, _match[_ids[0]]);
    }

    [Fact]
    [Trait("Verifies", "RAND-006")]
    [Trait("Verifies", "RAND-031")]
    public void TheArrowTakesBackEveryPressAClearingAndARestoring()
    {
        Press(0, Protected);
        Press(1, Vetoed);
        Press(0, Vetoed);
        Take(_steps.Clear(Cards));
        Assert.Equal([Cleared, Cleared, None, None, None], _match.Values);
        Take(_steps.Restore(Cards[0]));
        Assert.Equal([Protected, Cleared, None, None, None], _match.Values);

        Back();
        Assert.Equal([Cleared, Cleared, None, None, None], _match.Values);
        Back();
        Assert.Equal([Vetoed, Vetoed, None, None, None], _match.Values);
        Back();
        Assert.Equal([Protected, Vetoed, None, None, None], _match.Values);
        Press(0, Protected);
        Assert.Equal(None, _match[_ids[0]]);
        Back();
        Back();
        Back();
        Assert.All(_match.Values, state => Assert.Equal(None, state));
        Assert.False(_steps.CanGoBack(Cards));
        Assert.Empty(_steps.GoBack(Cards));
    }

    [Fact]
    [Trait("Verifies", "RAND-006")]
    public void AStepTakesBackOnlyWhatThisPageDid()
    {
        Press(0, Vetoed);
        Press(1, Vetoed);
        (_match[_ids[1]], _match[_ids[2]]) = (Protected, Vetoed);

        Back();

        Assert.Equal([None, Protected, Vetoed, None, None], _match.Values);
        Assert.False(_steps.CanGoBack(Cards));
    }

    [Fact]
    [Trait("Verifies", "RAND-032")]
    public void ACardThatLeftTheDrawIsNoStepAnyMore()
    {
        Press(0, Protected);
        Press(1, Vetoed);
        _match.Remove(_ids[1]);

        Assert.True(_steps.CanGoBack(Cards));
        Back();

        Assert.All(_match.Values, state => Assert.Equal(None, state));
    }

    private void Press(int card, DrawCardState mode)
    {
        _steps.Mode = mode;
        Take(_steps.Press(Cards.Single(one => one.Id == _ids[card])));
    }

    private void Back() => Take(_steps.GoBack(Cards));

    private void Take(IReadOnlyDictionary<Guid, DrawCardState> marks)
    {
        foreach (var (id, state) in marks) _match[id] = state;
    }
}
