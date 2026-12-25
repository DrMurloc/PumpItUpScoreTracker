using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RecapDeck(IReadOnlyList<PlainFacts> Facts)
{
    public CoverSlide? Cover { get; init; }

    public GoodbyeSlide? Goodbye { get; init; }

    public YearSlide? Year { get; init; }

    public TypeSlide? Type { get; init; }

    public EarlySlide? Early { get; init; }

    public GrudgeSlide? Grudge { get; init; }

    public RiseSlide? Rise { get; init; }

    public OlderMixesSlide? OlderMixes { get; init; }

    public CoOpSlide? CoOps { get; init; }

    public FlagSlide? Flag { get; init; }

    public CommunitySlide? Community { get; init; }

    public CardSlide? Card { get; init; }

    public IReadOnlyList<MixEnum> MixesOfItsCharts()
    {
        return (Card?.Proofs ?? []).OfType<PlainProof>().Select(proof => proof.Mix).Concat(Rise?.MixesOfItsCharts() ?? [])
            .Prepend(MixEnum.Phoenix2).Distinct().ToArray();
    }

    public IEnumerable<Guid> EverybodyInIt()
    {
        return new[]
        {
            Year?.Known, Type?.Known, Flag?.Others.Select(one => one.Id), Community?.Others.Select(one => one.Id)
        }.OfType<IEnumerable<Guid>>().SelectMany(people => people);
    }
}
