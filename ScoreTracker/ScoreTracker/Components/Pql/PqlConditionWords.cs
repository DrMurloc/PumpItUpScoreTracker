using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Pql;

public sealed partial class PqlConditionWords(IStringLocalizer<App> L, bool everyMix = false, bool overSeveralMixes = false)
{
    private const string AnyLetters = "%";
    private const string Yes = "true";
    private const string CoOp = "CoOp";

    public FilterWord Say(PqlMeaning meaning)
    {
        return meaning is PqlAsks asks
            ? new FilterWord(PqlFieldWords.Of(asks.Field, L, everyMix).Name, ValueOf(asks))
            : new FilterWord("", InOneLine(meaning));
    }

    public string InOneLine(PqlMeaning meaning)
    {
        return meaning switch
        {
            PqlAsks asks => $"{PqlFieldWords.Of(asks.Field, L, everyMix).Name}: {ValueOf(asks)}",
            PqlTurnedRound turned => L["not {0}", $"({InOneLine(turned.Of)})"],
            PqlJoined joined => InOneLine(joined),
            _ => ""
        };
    }

    public string InOneLine(IEnumerable<PqlMeaning> conditions)
    {
        return string.Join(" · ", conditions.Select(InOneLine));
    }

    public string InShort(PqlMeaning meaning)
    {
        if (meaning is not PqlAsks asks) return InOneLine(meaning);
        var isLeftOut = asks.Sign is "<>" or "notin" or "notcontains";
        var isPlain = asks.Sign is "=" or "in" or "contains" || isLeftOut;
        var words = PqlFieldWords.Of(asks.Field, L, everyMix);
        if (asks.Field == "level") return ValueOf(asks);
        var asksForAPiece = asks.Sign is "like" or "notlike" or "contains" or "notcontains";
        if (asks.Field == "debutMix" && !asksForAPiece) return WhereItCameOut(asks);
        if (asks.Field == "onMix" && !asksForAPiece) return WhereItWas(asks);
        if (asks.Field == "everLevel" && !asksForAPiece)
            return isLeftOut ? L["Never {0}", AnyOfThe(asks)] : L["Once {0}", ValueOf(asks)];
        if (asks.Field is "passedOn" or "change" && asks.Values is [{ First: null }])
            return asks.Field == "change"
                ? isLeftOut ? L["Changed"] : L["Unchanged"]
                : isLeftOut ? L["Passed somewhere"] : L["Passed nowhere"];
        if (everyMix && asks.Values is [{ First: null }] && WhatNobodyKnows(asks.Field, isLeftOut) is { } unknown) return unknown;
        if (isPlain && asks.Values.All(value => value is { First: not null, Last: null }) &&
            InShort(asks, asks.Values.Select(value => value.First!.Text).ToArray(), isLeftOut) is { } name) return name;
        return $"{words.Name} {ValueOf(asks)}";
    }

    public string ValueOf(PqlAsked value, string field)
    {
        if (value.First == null) return NobodyKnows(field);
        return value.Last == null ? End(value.First, field) : L["{0} to {1}", End(value.First, field), End(value.Last, field)];
    }

    public string AnyOf(IReadOnlyList<string> names)
    {
        return names.Count switch
        {
            0 => "",
            1 => names[0],
            _ => L["{0} or {1}", string.Join(", ", names.SkipLast(1)), names[^1]]
        };
    }

    private string InOneLine(PqlJoined joined)
    {
        var line = "";
        for (var i = 0; i < joined.All.Count; i++)
        {
            var one = joined.All[i] is PqlJoined ? $"({InOneLine(joined.All[i])})" : InOneLine(joined.All[i]);
            if (i == 0)
            {
                line = one;
                continue;
            }

            if (i > 1 && joined.WithAnd[i - 1] != joined.WithAnd[i - 2]) line = $"({line})";
            line = joined.WithAnd[i - 1] ? $"{line}, {one}" : L["{0} or {1}", line, one];
        }

        return line;
    }

    private string? InShort(PqlAsks asks, IReadOnlyList<string> values, bool isLeftOut)
    {
        var isYes = values[0] == Yes != isLeftOut;
        return asks.Field switch
        {
            "passed" => isYes ? L["PQL: Passed"] : L["Randomizer: Not passed"],
            "played" => isYes ? L["PQL: Played"] : L["Randomizer: Not played"],
            "debut" when isYes && overSeveralMixes => L["New there"],
            "debut" => isYes ? L["New in this mix"] : L["From older mixes"],
            "bpmChanges" => isYes ? L["Changes speed"] : L["Steady speed"],
            "songType" when !isLeftOut && values is ["Arcade"] => L["Arcade only"],
            "songType" => OnlyOrNo(values.Select(KindOfSongs).ToArray(), isLeftOut),
            "channel" => OnlyOrNo(values, isLeftOut),
            "skill" => isLeftOut ? L["No {0}", AnyOf(values)] : L["With {0}", AnyOf(values)],
            "savedIn" when !isLeftOut => AnyOf(values.Select(ListOf).ToArray()),
            "savedIn" when everyMix && values is ["To Do"] => L["Not on your To Do list"],
            "savedIn" when everyMix && values is ["Favorites"] => L["Not in your Favorites"],
            "song" when isLeftOut => L["not {0}", InQuotes(values)],
            "song" => InQuotes(values),
            "change" => WhatHappened(values, isLeftOut),
            "passedOn" when !asks.Sign.EndsWith("contains", StringComparison.Ordinal) => isLeftOut ? L["Not passed on {0}", AnyOf(values)] : L["Passed on {0}", AnyOf(values)],
            "stepArtist" => isLeftOut
                ? L["Not stepped by {0}", AnyOf(values)]
                : L["Charts: Steps by {0}", AnyOf(values)],
            "artist" => isLeftOut ? L["Not by {0}", InQuotes(values)] : L["PQL: By {0}", InQuotes(values)],
            _ => null
        };
    }

    private string? WhatNobodyKnows(string field, bool isLeftOut)
    {
        return (field, isLeftOut) switch
        {
            ("savedIn", false) => L["On neither of your lists"],
            ("savedIn", true) => L["On one of your lists"],
            ("stepArtist", false) => L["Step artist not known"],
            ("artist", false) => L["Song artist not known"],
            _ => null
        };
    }

    private string AnyOfThe(PqlAsks asks)
    {
        return AnyOf(asks.Values.Select(one => ValueOf(one, asks.Field)).ToArray());
    }

    private string WhereItWas(PqlAsks asks)
    {
        var mixes = AnyOfThe(asks);
        return asks.Sign switch
        {
            "<>" or "notin" => L["Not on {0}", mixes],
            "<" => L["Was on a mix before {0}", mixes],
            ">" => L["Was on a mix after {0}", mixes],
            ">=" => L["Was on {0} or newer", mixes],
            "<=" => L["Was on {0} or older", mixes],
            _ => L["Was on {0}", mixes]
        };
    }

    private string? WhatHappened(IReadOnlyList<string> changes, bool isLeftOut)
    {
        return changes switch
        {
            ["Uprated"] => isLeftOut ? L["Not uprated"] : L["Uprated"],
            ["Downrated"] => isLeftOut ? L["Not downrated"] : L["Downrated"],
            ["Back"] => isLeftOut ? L["Not back again"] : L["Back again"],
            ["Uprated", "Downrated"] when !isLeftOut => L["Uprated or downrated"],
            _ => null
        };
    }

    private string WhereItCameOut(PqlAsks asks)
    {
        var mixes = AnyOfThe(asks);
        return asks.Sign switch
        {
            "<>" or "notin" => L["Didn’t start on {0}", mixes],
            "<" => L["From before {0}", mixes],
            ">" => L["From after {0}", mixes],
            ">=" => L["From {0} or newer", mixes],
            "<=" => L["From {0} or before", mixes],
            _ => L["Charts: Since {0}", mixes]
        };
    }

    private string OnlyOrNo(IReadOnlyList<string> values, bool isLeftOut)
    {
        return isLeftOut ? L["No {0}", AnyOf(values)] : L["PQL: Only {0}", AnyOf(values)];
    }

    private string InQuotes(IReadOnlyList<string> values)
    {
        return AnyOf(values.Select(value => $"“{value}”").ToArray());
    }

    private string KindOfSongs(string songType)
    {
        return songType switch
        {
            "Short Cut" => L["short cuts"],
            "Full Song" => L["full songs"],
            "Remix" => L["remixes"],
            _ => songType
        };
    }

    private string ListOf(string list)
    {
        return list switch
        {
            "To Do" => L["On your To Do list"],
            "Favorites" => L["In your Favorites"],
            _ => list
        };
    }

    private string ValueOf(PqlAsks asks)
    {
        var words = PqlFieldWords.Of(asks.Field, L, everyMix);
        if (asks.Sign is "like" or "notlike" && asks.Values[0].First?.Text == AnyLetters)
            return asks.Sign == "like" ? L["known"] : L["not known"];
        if (words.IsYesOrNo && asks.Values[0].First is { } answer)
            return (answer.Text == Yes) == (asks.Sign == "=") ? L["yes"] : L["no"];

        var named = asks.Values.Where(value => value.First != null).ToArray();
        if (asks.Sign is "<>" or "notin" && named.Length < asks.Values.Count && asks.Field is not ("passedOn" or "change"))
            return named.Length == 0 ? L["known"] : $"{L["known"]}, {ValueOf(asks with { Values = named })}";

        var value = AnyOf(asks.Values.Select(one => ValueOf(one, asks.Field)).ToArray());
        return asks.Sign switch
        {
            "<>" or "notin" => L["not {0}", value],
            ">" => words.HasNamesInOrder ? L["{0} than {1}", words.More!, value] : L["over {0}", value],
            ">=" => words.HasNamesInOrder ? L["{1} or {0}", words.More!, value] : L["{0} and up", value],
            "<" => words.HasNamesInOrder ? L["{0} than {1}", words.Less!, value] : L["under {0}", value],
            "<=" => words.HasNamesInOrder ? L["{1} or {0}", words.Less!, value] : L["PQL: up to {0}", value],
            "contains" => L["with “{0}” in it", value],
            "notcontains" => L["without “{0}”", value],
            "like" => L["like “{0}”", value],
            "notlike" => L["not like “{0}”", value],
            _ => value
        };
    }

    private string NobodyKnows(string field)
    {
        return field switch
        {
            "savedIn" => L["on neither list"],
            "countsIn" => L["doesn’t count"],
            "passedOn" => L["PQL: nowhere"],
            "change" => L["PQL: nothing"],
            "grade" or "score" or "plate" or "recordedDays" => L["PQL: none yet"],
            _ => L["not known"]
        };
    }

    private string End(PqlAskedEnd end, string field)
    {
        if (end.Number is { } number) return number.ToString("#,0.##");
        if (field is not ("level" or "everLevel")) return end.Text;
        return end.Text switch
        {
            "S" => L["any Single"],
            "D" => L["any Double"],
            CoOp => L["any Co-op"],
            _ when end.Text.StartsWith(CoOp, StringComparison.Ordinal) => L["Co-op ×{0}", end.Text[CoOp.Length..]],
            _ => OldLevel().Match(end.Text) is { Success: true } old &&
                 LegacySlotHelperMethods.TryParseLegacySlot(old.Groups[1].Value, out var name)
                ? old.Groups[2].Length == 0 ? L["Any {0}", name.GetName()] : $"{name.GetName()} {old.Groups[2].Value}"
                : end.Text
        };
    }

    [GeneratedRegex("^([a-z]+)([0-9]*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OldLevel();
}
