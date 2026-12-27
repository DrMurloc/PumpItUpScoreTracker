using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RecapDeck(IReadOnlyList<PlainFacts> Facts)
{
    public CoverSlide? Cover { get; init; }

    public HelloSlide? Hello { get; init; }

    public NameGotHereFirstSlide? NameGotHereFirst { get; init; }

    public BroughtSlide? Brought { get; init; }

    public GoodbyeSlide? Goodbye { get; init; }

    public NumbersSlide? Numbers { get; init; }

    public AheadSlide? Ahead { get; init; }

    public YearSlide? Year { get; init; }

    public TypeSlide? Type { get; init; }

    public EarlySlide? Early { get; init; }

    public ScoreOnAMix? HardestPass { get; init; }

    public GrudgeSlide? Grudge { get; init; }

    public RiseSlide? Rise { get; init; }

    public OlderMixesSlide? OlderMixes { get; init; }

    public CoOpSlide? CoOps { get; init; }

    public FlagSlide? Flag { get; init; }

    public CommunitySlide? Community { get; init; }

    public CardSlide? Card { get; init; }

    public MoreSlide? More { get; init; }

    public InTheWorld? InTheWorld { get; init; }

    public WholeSetSlide? TheWholeSet { get; init; }

    public WhatComesNext? Next { get; init; }

    public IReadOnlyList<Guid> Known { get; init; } = Array.Empty<Guid>();

    public IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> KnownFrom { get; init; } = new Dictionary<Guid, IReadOnlyList<Guid>>();

    public IReadOnlyList<MixEnum> MixesOfItsCharts()
    {
        return (Card?.Proofs ?? []).OfType<PlainProof>().Select(proof => proof.Mix).Concat(Rise?.MixesOfItsCharts() ?? [])
            .Concat((Brought?.ChartsByName ?? []).Append(Ahead?.Score).Append(HardestPass).OfType<ScoreOnAMix>().Select(score => score.Mix))
            .Concat((More?.Doors ?? []).OfType<MoreDoor.ThirdCabinetsTheCharm>().Select(third => third.Newest))
            .Concat(Year?.What is WhatHappened.TheBreakthroughOnPhoenix { FirstChartWhenNotTheirHardestOfAll: not null }
                ? [MixEnum.Phoenix]
                : [])
            .Concat(Numbers?.LongestCombo is { } combo ? [combo.Mix] : [])
            .Prepend(MixEnum.Phoenix2).Distinct().ToArray();
    }

    public IEnumerable<Guid> EverybodyInIt()
    {
        return new[]
        {
            Known, Year?.Known, Type?.Known, Flag?.Others.Select(one => one.Id), Community?.Others.Select(one => one.Id),
            More?.Doors.OfType<MoreDoor.DancePartner>().Select(partner => partner.PersonId), InTheWorld?.InFirstToo
        }.OfType<IEnumerable<Guid>>().SelectMany(people => people).Where(person => person != Guid.Empty);
    }

    public RecapDeck ForSomebodyWhoMayRead(IReadOnlyCollection<Guid> communities)
    {
        var known = KnownFrom.Where(community => communities.Contains(community.Key)).SelectMany(community => community.Value).ToHashSet();
        var mayReadTheirs = Community == null || communities.Contains(Community.CommunityId);
        if (mayReadTheirs && Known.All(known.Contains)) return this;

        return this with
        {
            Known = Known.Where(known.Contains).ToArray(),
            Year = Year == null ? null : Year with { Known = Year.Known.Where(known.Contains).ToArray() },
            Type = Type == null ? null : Type with { Known = Type.Known.Where(known.Contains).ToArray() },
            Flag = Flag == null ? null : Flag with { Others = KnownFirst(Flag.Others, one => one.Id) },
            InTheWorld = InTheWorld == null ? null : InTheWorld with { InFirstToo = KnownFirst(InTheWorld.InFirstToo, one => one) },
            Community = mayReadTheirs ? Community : Community! with { Others = Community.Others.Select(one => Somebody.Unnamed(one.Type)).ToArray() }
        };

        T[] KnownFirst<T>(IEnumerable<T> people, Func<T, Guid> idOf)
        {
            return people.OrderByDescending(one => known.Contains(idOf(one)))
                .ThenBy(one => known.Contains(idOf(one)) ? Guid.Empty : idOf(one)).ToArray();
        }
    }
}
