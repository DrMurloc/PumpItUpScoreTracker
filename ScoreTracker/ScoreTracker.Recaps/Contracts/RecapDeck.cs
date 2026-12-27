using System.Text.Json.Serialization;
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

    public IReadOnlyList<CommunitySlide> Communities { get; init; } = Array.Empty<CommunitySlide>();

    [JsonIgnore] public CommunitySlide? Community => Communities.FirstOrDefault();

    public CardSlide? Card { get; init; }

    public MoreSlide? More { get; init; }

    public InTheWorld? InTheWorld { get; init; }

    public WholeSetSlide? TheWholeSet { get; init; }

    public WhatComesNext? Next { get; init; }

    public IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> KnownFrom { get; init; } = new Dictionary<Guid, IReadOnlyList<Guid>>();

    public IReadOnlyDictionary<Guid, int> SongsWith { get; init; } = new Dictionary<Guid, int>();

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
            Known(), Year?.Known, Type?.Known, Flag?.Others.Select(one => one.Id), Community?.Others.Select(one => one.Id),
            More?.Doors.OfType<MoreDoor.DancePartner>().Select(partner => partner.PersonId), InTheWorld?.InFirstToo
        }.OfType<IEnumerable<Guid>>().SelectMany(people => people);
    }

    public IReadOnlyList<Guid> Known()
    {
        return ClosestFirst(KnownFrom.Values.SelectMany(people => people).Distinct(), person => person);
    }

    public RecapDeck ForSomebodyWhoMayRead(IReadOnlyCollection<Guid> communities)
    {
        var deck = this with { KnownFrom = KnownFrom.Where(community => communities.Contains(community.Key)).ToDictionary() };
        var known = deck.Known();
        return deck with
        {
            Year = Year == null ? null : Year with { Known = known.Where(Year.Known.Contains).ToArray() },
            Type = Type == null ? null : Type with { Known = known.Where(Type.Known.Contains).ToArray() },
            Flag = Flag == null
                ? null
                : Flag with { Others = deck.ClosestFirst(Flag.Others, one => one.Id), Known = Flag.Others.Count(one => known.Contains(one.Id)) },
            Communities = Communities.Where(slide => communities.Contains(slide.CommunityId))
                .Select(slide => slide with { Others = deck.ClosestFirst(slide.Others, one => one.Id) }).ToArray(),
            InTheWorld = InTheWorld == null ? null : InTheWorld with { InFirstToo = deck.ClosestFirst(InTheWorld.InFirstToo, one => one) }
        };
    }

    private T[] ClosestFirst<T>(IEnumerable<T> people, Func<T, Guid> idOf)
    {
        var communitiesWith = KnownFrom.Values.SelectMany(others => others).CountBy(other => other).ToDictionary();
        return people.OrderByDescending(one => communitiesWith.ContainsKey(idOf(one)))
            .ThenByDescending(one => SongsWith.GetValueOrDefault(idOf(one)))
            .ThenByDescending(one => communitiesWith.GetValueOrDefault(idOf(one))).ThenBy(idOf).ToArray();
    }
}
