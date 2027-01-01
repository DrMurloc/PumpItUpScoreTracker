using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Pql;

public sealed partial class PqlWords(IStringLocalizer<App> L, IReadOnlyCollection<MixEnum> mixes, bool everyMix = false)
{
    public PqlWords(IStringLocalizer<App> L, MixEnum mix, bool everyMix = false) : this(L, [mix], everyMix)
    {
    }

    private readonly PqlConditionWords _conditions = new(L, everyMix, mixes.Count > 1);

    public FilterHelp Say(PqlHelp help, bool isSearching = false)
    {
        return new FilterHelp(help.Text, help.Pieces.Select(PqlSentence.Of).ToArray())
        {
            Ahead = help.Ahead,
            Writes = help.WrittenCaret is { } caret ? new FilterText(help.Text, caret) : null,
            Whole = help.Whole,
            IsWhole = help.IsWhole,
            Count = help.Count,
            Words = help.Conditions.Select(condition => _conditions.Say(condition.Means)).ToArray(),
            Wrong = help.Wrong is { } wrong
                ? new FilterProblem(wrong.At.Select(Of).ToArray(), Say(wrong.Says), wrong.Mends.Select(Say).ToArray())
                : null,
            Note = help.Surprise is { } surprise
                ? new FilterNote(Say(surprise.Says), surprise.Mends.Select(Say).ToArray())
                : null,
            Next = help.Next.Select(offer => Say(offer, help.AllFields)).ToArray(),
            List = help.List is { } list ? Say(list, help.AllFields) : null,
            Facts = help.Fields is { } fields ? Say(fields, isSearching, help.AllFields) : null,
            Example = help.Example
        };
    }

    public string InShort(PqlHelpCondition condition)
    {
        return _conditions.InShort(condition.Means);
    }

    private static FilterPlace Of(PqlHelpPlace place)
    {
        return new FilterPlace(place.From, place.To);
    }

    private FilterMend Say(PqlHelpMend mend)
    {
        return new FilterMend(mend.Words switch
        {
            PqlMendWords.TakeItOut => PqlSentence.Plain(L["Take it out"]),
            PqlMendWords.Without => PqlSentence.Of(L["Without {0}"], PqlSentence.Code(mend.Pql)),
            _ => PqlSentence.Code(mend.Pql)
        }, mend.Text, mend.Count);
    }

    private FilterOffers Say(PqlHelpOffers offers, int allFields)
    {
        return new FilterOffers(Of(offers.Shape), offers.Groups.Select(group => new OfferGroup(
            group.Title is { } title ? InWords(title) : null,
            group.Offers.Select(offer => Say(offer, allFields)).ToArray())).ToArray())
        {
            Head = offers.Head is { } head ? Say(head) : [],
            Hint = offers.Hint is { } hint ? Say(hint) : [],
            Lit = offers.Lit,
            Parts = offers.Parts.Select(Of).ToArray(),
            Part = offers.Part is { } part ? Of(part) : null,
            Without = offers.Without is { } without ? Say(without) : null
        };
    }

    private static FilterShape Of(PqlShape shape)
    {
        return shape switch
        {
            PqlShape.Fields => FilterShape.Fields,
            PqlShape.Signs => FilterShape.Signs,
            PqlShape.Chips => FilterShape.Chips,
            PqlShape.Levels => FilterShape.Levels,
            _ => FilterShape.Rows
        };
    }

    private FilterOffer Say(PqlHelpOffer offer, int allFields)
    {
        var field = offer is { Kind: PqlOfferKind.Field, Field: { } name } ? WordsOf(name) : null;
        return new FilterOffer(offer.Id, MainOf(offer, allFields))
        {
            Sample = field == null ? null : offer.Sample,
            Name = field?.Name,
            Says = offer.Kind == PqlOfferKind.AllFields ? L["By name, meaning or value"]
                : field?.Holds ?? (offer.Means.Count > 0 ? WhatItMeans(offer) : WhatItSays(offer.Says)),
            Group = field == null || offer.Field == null ? null : NameOf(GroupOf(offer.Field)),
            Found = offer.Found is { } found
                ? PqlSentence.Marked(PqlSentence.Plain(found.Word), found.Typed)
                : [],
            Count = offer.Count,
            LeadsNowhere = offer.LeadsNowhere,
            IsTicked = offer.IsTicked,
            Side = offer.Side,
            IsWholeSide = offer.IsWholeSide,
            Song = offer.Song,
            Place = offer.Place,
            IsLarge = offer.Kind is PqlOfferKind.Ready or PqlOfferKind.Answer,
            Takes = offer.Text == null ? null : new FilterText(offer.Text, offer.Caret),
            Then = offer.Then switch
            {
                PqlThen.IsDone => FilterThen.IsDone,
                PqlThen.Stays => FilterThen.Stays,
                _ => FilterThen.GoesOn
            },
            Opens = offer.Kind switch
            {
                PqlOfferKind.AllFields => FilterOpens.AllFields,
                PqlOfferKind.Guide => FilterOpens.Guide,
                _ => FilterOpens.Nothing
            }
        };
    }

    private string? WhatItSays(PqlHelpLine? says)
    {
        return says != null && InWords(says) is { Length: > 0 } words ? words : null;
    }

    private string WhatItMeans(PqlHelpOffer offer)
    {
        return offer.Kind == PqlOfferKind.Ready
            ? _conditions.InOneLine(offer.Means)
            : _conditions.Say(offer.Means[0]).Value;
    }

    private IReadOnlyList<FilterPiece> MainOf(PqlHelpOffer offer, int allFields)
    {
        return offer.Kind switch
        {
            PqlOfferKind.AllFields => PqlSentence.Plain(L["All {0} fields…", allFields]),
            PqlOfferKind.Guide => PqlSentence.Plain(L["How to filter"]),
            PqlOfferKind.AnotherNumber => PqlSentence.Plain(L["Another number"]),
            PqlOfferKind.AnotherLength => PqlSentence.Plain(L["Another length"]),
            PqlOfferKind.Value when offer.Side != null || (offer.Field == "level" && offer.Main != "none") =>
                PqlSentence.Marked([new FilterPiece(offer.Main, FilterInk.Level) { Side = offer.Side }], offer.Typed),
            _ => PqlSentence.Code(offer.Main, offer.Typed)
        };
    }

    private FilterFacts Say(PqlHelpFields fields, bool isSearching, int allFields)
    {
        var facts = fields.Fields.Select(field => (field.Group, Fact: Say(field, allFields))).ToArray();
        return new FilterFacts(fields.Count, L["{0} fields on {1}", fields.All, TheMix], isSearching
            ? [new FactGroup(null, facts.Select(fact => fact.Fact).ToArray())]
            : facts.GroupBy(fact => fact.Group)
                .Select(group => new FactGroup(NameOf(group.Key), group.Select(fact => fact.Fact).ToArray())).ToArray())
        {
            Rest = fields.MoreOnceSignedIn > 0
                ? L["{0} more about you, once you’re signed in.", fields.MoreOnceSignedIn]
                : (string?)null
        };
    }

    private FilterFact Say(PqlHelpField field, int allFields)
    {
        return new FilterFact(field.Name, field.Sample, WordsOf(field.Name).Holds)
        {
            Why = field.Why, Lacking = field.Lacking == 0 ? null : field.Lacking,
            Inside = field.Inside is { } inside
                ? new FilterInside(inside.Has, inside.Of, TipsFor(field.Name, inside).ToArray(),
                    Say(inside.Signs, allFields), inside.Values is { } values ? Say(values, allFields) : null)
                : null
        };
    }

    private IEnumerable<IReadOnlyList<FilterPiece>> TipsFor(string field, PqlHelpInside inside)
    {
        if (field == "level")
        {
            yield return PqlSentence.Of(L["`s20-22`, `d21+` or `s20 d21` is enough. `D` alone is every Double"]);
            yield return PqlSentence.Of(L["`level = S` holds Singles and Single Performances."]);
            yield return PqlSentence.Of(L["`level = D` holds Doubles, Half-Doubles and Double Performances."]);
            yield return PqlSentence.Of(L["`type` takes one of them out: `level = D20 and type <> 'Half-Double'`."]);
        }

        if (field == "onMix") yield return PqlSentence.Of(L["`onMix <> 'Phoenix 2'` is what Phoenix 2 hasn’t got"]);
        if (field == "everLevel") yield return PqlSentence.Of(L["Names from before Exceed too: `everLevel = Crazy9`"]);
        if (field == "passedOn") yield return PqlSentence.Of(L["`none` is nowhere"]);
        if (inside.IsEnough is { } enough) yield return PqlSentence.Of(L["{0} is enough"], PqlSentence.Code(enough));
        if (field == "song")
            yield return PqlSentence.Of(L["{0} finds a piece of it"], PqlSentence.Code("song love"));
        if (field == "songType")
            yield return PqlSentence.Of(L["Quotes can be left out: {0}"], PqlSentence.Code("songType = remix"));
        if (field == "score" && everyMix)
            yield return PqlSentence.Plain(L["What you haven’t passed has none, and mixes before Phoenix give letters alone"]);
        else if (field is "grade" or "score" or "plate")
            yield return PqlSentence.Plain(L["What you haven’t passed has none"]);
        if (field == "recordedDays") yield return PqlSentence.Plain(L["What you haven’t played has none"]);
        if (everyMix && inside.Has < inside.Of && WhoHasNone(field) is { } who) yield return PqlSentence.Plain(who);
        if (inside.Example is { } example)
            yield return PqlSentence.Of(L["For example {0}"], PqlSentence.Plain(WhatItHas(example)));
        if (inside.FoundAs.Count > 0)
            yield return PqlSentence.Of(L["Also found as {0}"], PqlSentence.Plain(string.Join(", ", inside.FoundAs)));
    }

    private string? WhoHasNone(string field)
    {
        return field switch
        {
            "skill" or "nps" => L["Known for charts since Phoenix"],
            "noteCount" or "passDifficulty" => L["Known from Phoenix on"],
            "stepArtist" => L["Some charts credit nobody"],
            "artist" => L["A few songs name nobody"],
            "bpm" or "slowestBpm" or "fastestBpm" => L["Some songs have none"],
            "bpmChanges" => L["Some songs have no BPM"],
            "duration" => L["Not known for many older songs"],
            "scoringLevel" => L["From Phoenix on. On older mixes it’s how players voted"],
            "change" => L["Most charts stayed as they were"],
            "passedOn" => L["What you’ve passed nowhere has none"],
            _ => (string?)null
        };
    }

    private string TheMix => mixes.Count == 1 ? mixes.First().GetName()
        : mixes.Count == Enum.GetValues<MixEnum>().Length ? L["any mix (small)"] : L["these mixes"];

    private PqlFieldWords WordsOf(string field)
    {
        return PqlFieldWords.Of(field, L, everyMix);
    }

    private string WhatItHas(PqlHelpExample example)
    {
        var levels = string.Join(", ", example.Levels);
        if (example.Means is not PqlAsks asks) return $"{example.Song}: {levels}";
        var values = asks.Values.Select(value => WordsOf(asks.Field).IsYesOrNo
            ? value.First?.Text == "true" ? L["yes"] : L["no"]
            : _conditions.ValueOf(value, asks.Field));
        return $"{example.Song} {levels}: {string.Join(", ", values)}";
    }

    private PqlFieldGroup GroupOf(string field)
    {
        return field switch
        {
            "debut" when !everyMix => PqlFieldGroup.Chart,
            "level" or "type" or "skill" or "noteCount" or "nps" or "stepArtist" or "version" => PqlFieldGroup.Chart,
            "onMix" or "debutMix" or "everLevel" or "change" or "debut" => PqlFieldGroup.Mixes,
            "passDifficulty" or "scoreDifficulty" or "scoringLevel" => PqlFieldGroup.HowHard,
            "passed" or "played" or "grade" or "score" or "plate" or "passedOn" or "savedIn" or "countsIn" or "recordedDays" =>
                PqlFieldGroup.You,
            _ => PqlFieldGroup.Song
        };
    }

    private string NameOf(PqlFieldGroup group)
    {
        return group switch
        {
            PqlFieldGroup.Chart => L["Chart"],
            PqlFieldGroup.Mixes => L["Mixes"],
            PqlFieldGroup.Song => L["Song"],
            PqlFieldGroup.HowHard => L["How hard"],
            _ => L["You"]
        };
    }
}
