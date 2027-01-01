using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Pql;

public sealed partial class PqlWords
{
    public IReadOnlyList<FilterPiece> Say(PqlHelpLine line)
    {
        return Sentence(line) ?? PqlSentence.Plain(Words(line) ?? "");
    }

    public string InWords(PqlHelpLine line)
    {
        return Words(line) ?? string.Concat((Sentence(line) ?? []).Select(piece => piece.Text));
    }

    private IReadOnlyList<FilterPiece>? Sentence(PqlHelpLine line)
    {
        IReadOnlyList<FilterPiece> Pql(int at) => PqlSentence.Code(line.Pql[at]);
        IReadOnlyList<FilterPiece> Number(int at) => PqlSentence.Plain(line.Numbers[at].ToString("#,0.##"));
        var onTheMix = PqlSentence.Plain(TheMix);
        var isOne = line.Numbers is [1, ..];
        return line.Says switch
        {
            PqlSays.DidYouMeanThis => PqlSentence.Of(L["Did you mean this?"]),
            PqlSays.NoSuchThing => PqlSentence.Of(L["There’s no {0} here."], Pql(0)),
            PqlSays.DoesNotBelongHere => PqlSentence.Of(L["{0} doesn’t belong here."], Pql(0)),
            PqlSays.PickWhatComesAfter => PqlSentence.Of(L["Pick what comes after {0}."], Pql(0)),
            PqlSays.PickWhatGoesBetweenBrackets => PqlSentence.Of(L["Pick what goes between the `( )`."]),
            PqlSays.NothingBetweenBrackets => PqlSentence.Of(L["There’s nothing between these `( )`."]),
            PqlSays.NoBracketToClose => PqlSentence.Of(L["There’s no `(` for this `)`."]),
            PqlSays.WhatGoesBetween => PqlSentence.Of(L["What goes between {0} and {1}?"], Pql(0), Pql(1)),
            PqlSays.BothOrOne => PqlSentence.Of(L["Should both fit, or is one enough?"]),
            PqlSays.LeaveOutWhich => PqlSentence.Of(L["Leave out which of these?"]),
            PqlSays.WhichSide => PqlSentence.Of(L["Singles, Doubles or both?"]),
            PqlSays.NumberOfWhat => PqlSentence.Of(L["{0} of what?"], Pql(0)),
            PqlSays.FromHereToThere => PqlSentence.Of(L["From {0} to {1}?"], Pql(0), Pql(1)),
            PqlSays.StartsWithAField => PqlSentence.Of(L["A filter starts with its first field."]),
            PqlSays.NeedsSomethingInFront => PqlSentence.Of(L["{0} needs something in front, like {1}."], Pql(0), Pql(1)),
            PqlSays.IsAboutYou when line.Pql.Count > 1 => PqlSentence.Of(L["{0} are about you. Sign in to use them."],
                AllOf(line.Pql)),
            PqlSays.IsAboutYou => PqlSentence.Of(L["{0} is about you. Sign in to use it."], Pql(0)),
            PqlSays.NeedsAnOrder => PqlSentence.Of(L["{0} needs an order, and {1} has none."], Pql(0), Pql(1)),
            PqlSays.IsForNames => PqlSentence.Of(L["{0} is for names, not for {1}."], Pql(0), Pql(1)),
            PqlSays.NeedsALevel => PqlSentence.Of(L["{0} needs a level, like {1}."], Pql(0), Pql(1)),
            PqlSays.NeedsANumber => PqlSentence.Of(L["{0} needs a number, like {1}."], Pql(0), Pql(1)),
            PqlSays.IsWrittenLike => PqlSentence.Of(L["{0} is written like {1}."], Pql(0), Pql(1)),
            PqlSays.LevelsGo => PqlSentence.Of(L["Levels go from {0} to {1}."], Number(0), Number(1)),
            PqlSays.CoOpsAreFor => PqlSentence.Of(L["Co-ops are for {0} to {1} players."], Number(0), Number(1)),
            PqlSays.EveryChartHasALevel => PqlSentence.Of(L["Every chart has a level."]),
            PqlSays.EveryChartHasOne => PqlSentence.Of(L["Every chart has one."]),
            PqlSays.WholeSideButNeedsOneLevel => PqlSentence.Of(L["{0} is a whole side. {1} needs one level."], Pql(0),
                Pql(1)),
            PqlSays.WholeSideInASpan => PqlSentence.Of(
                L["{0} is a whole side. A span goes from one level to another."], Pql(0)),
            PqlSays.OnTwoSides => PqlSentence.Of(L["{0} and {1} are on two sides."], Pql(0), Pql(1)),
            PqlSays.BelongsTo => PqlSentence.Of(L["{0} belongs to {1}."], Pql(0), Pql(1)),
            PqlSays.HasNo => PqlSentence.Of(L["{0} has no {1}."], Pql(0), Pql(1)),
            PqlSays.NoneGoesWithIsAndIsNot => PqlSentence.Of(L["`none` goes with `=` or `<>`."]),
            PqlSays.TypeAPieceOfTheName => PqlSentence.Of(L["Type a piece of the name between the `' '`."]),
            PqlSays.TooLong => PqlSentence.Of(L["That’s too long. Make it shorter."]),

            PqlSays.ReadLeftToRight => PqlSentence.Of(L["Left to right it’s {0}. The other way it’s {1}."], Number(0),
                Number(1)),
            PqlSays.ReadLeftToRightOfThree => PqlSentence.Of(L["Left to right it’s {0}. There are two other ways:"],
                Number(0)),
            PqlSays.NotCoversAllThatFollows => PqlSentence.Of(
                L["`not` covers all that follows. For the first alone it’s {0}."], Number(0)),
            PqlSays.TwoAnswers => PqlSentence.Of(L["No chart has two answers for {0}. Did you mean either?"], Pql(0)),
            PqlSays.EveryChartFits => PqlSentence.Of(L["Every chart fits this."]),
            PqlSays.NoChartFits => PqlSentence.Of(L["No chart fits this."]),
            PqlSays.NothingFitsAllOfIt => PqlSentence.Of(L["Nothing fits all of it. Without {0} it’s {1}."], Pql(0),
                Number(0)),
            PqlSays.NoSongCalledJust => PqlSentence.Of(L["No song is called just {0}."], Pql(0)),
            PqlSays.NoArtistCalledJust => PqlSentence.Of(L["No artist is called just {0}."], Pql(0)),
            PqlSays.NoSuchLevelOnTheMix => PqlSentence.Of(L["There’s no {0} on {1}. The last one is {2}."], Pql(0),
                onTheMix, Pql(1)),
            PqlSays.AnotherMixHas => PqlSentence.Of(L["{0} has no {1}. Another mix has."], onTheMix, Pql(0)),
            PqlSays.AnotherMixHadIt => PqlSentence.Of(L["There was no {0} on {1}. {2} had it."], Pql(0), onTheMix,
                PqlSentence.Plain(line.Pql[1])),
            PqlSays.NobodyHasItsCharts => PqlSentence.Of(L["Nobody has the charts of {0} yet."], Pql(0)),
            PqlSays.LevelsHadNames => PqlSentence.Of(L["Before Exceed a level had a name, on a scale of its own."]),
            PqlSays.LettersAndNoScores => PqlSentence.Of(L["On {0} there are letters, and no scores."], onTheMix),
            PqlSays.NobodyKnows => PqlSentence.Of(L["Nobody knows {0} on {1}."], Pql(0), onTheMix),
            PqlSays.TheseAreOtherTypes => PqlSentence.Of(
                L[isOne ? "{0} of these is a {1}." : "{0} of these are {1}."], Number(0),
                PqlSentence.Plain(_conditions.AnyOf(line.Pql))),
            PqlSays.TheseChangeSpeed => PqlSentence.Of(
                L[isOne ? "{0} of these changes speed on the way." : "{0} of these change speed on the way."], Number(0)),
            PqlSays.MoreMightFit => PqlSentence.Of(
                L[isOne ? "{0} more might fit, but its {1} isn’t known." : "{0} more might fit, but their {1} isn’t known."],
                Number(0), Pql(0)),
            PqlSays.MoreHaveNoneOfYours => PqlSentence.Of(
                L[isOne ? "{0} more has no {1} of yours." : "{0} more have no {1} of yours."], Number(0), Pql(0)),
            PqlSays.ThatIsExactly => PqlSentence.Of(L["That’s {0} alone. From {1} to {2} it’s {3}."],
                PqlSentence.Plain(line.Pql[0]), PqlSentence.Plain(line.Pql[1]), PqlSentence.Plain(line.Pql[2]), Number(0)),
            PqlSays.AsksAboutYou => PqlSentence.Of(L["This asks about you, whoever sent it."]),

            PqlSays.NothingHere => PqlSentence.Of(L["There’s no {0} here"], Pql(0)),
            PqlSays.ThePiece => Pql(0),
            PqlSays.LettersOfAPattern => PqlSentence.Of(L["`%` is any letters, `_` is one"]),
            PqlSays.FromTo => PqlSentence.Of(L["From {0} to …"], Pql(0)),
            PqlSays.ReachesFromTo => PqlSentence.Of(L["{0} to {1} on {2}"],
                line.Numbers.Count > 0 ? Number(0) : PqlSentence.Plain(line.Pql[0]),
                line.Numbers.Count > 0 ? Number(1) : PqlSentence.Plain(line.Pql[1]), onTheMix),
            PqlSays.Without => PqlSentence.Of(L["PQL: without {0}"], Pql(0)),
            _ => null
        };
    }

    private IReadOnlyList<FilterPiece> AllOf(IReadOnlyList<string> pql)
    {
        var first = pql.SkipLast(1).SelectMany((one, i) => i == 0
            ? PqlSentence.Code(one)
            : [..PqlSentence.Plain(", "), ..PqlSentence.Code(one)]).ToArray();
        return PqlSentence.Of(L["{0} and {1}"], first, PqlSentence.Code(pql[^1]));
    }

    private string? Words(PqlHelpLine line)
    {
        return line.Says switch
        {
            PqlSays.FilterBy => L["Filter by"],
            PqlSays.LeaveOut => L["Leave out"],
            PqlSays.AndNow => L["And now?"],
            PqlSays.StartWithOneOfThese => L["Start with one of these"],
            PqlSays.UsedLast => L["You used these last"],
            PqlSays.TheField => WordsOf(line.Pql[0]).Name,
            PqlSays.Singles => L["Single"],
            PqlSays.Doubles => L["Double"],
            PqlSays.CoOps => L["LevelMap: Co-op"],
            PqlSays.EitherSide => L["Either side"],
            PqlSays.BeforeExceed => L["Before Exceed, a scale of its own"],

            PqlSays.WhatTheFieldHolds => WordsOf(line.Pql[0]).Holds,
            PqlSays.PressAsManyAsYouLike => L["Press as many as you like"],
            PqlSays.TypeToMakeThisShorter => L["Type a few letters to make this shorter"],
            PqlSays.TypeAPieceOfTheSong => L["Type a piece of the song’s name"],
            PqlSays.TypeAPieceOfTheArtist => L["Type a piece of the artist’s name"],
            PqlSays.NoArtistHas => L["No artist has “{0}” in its name", line.Pql[0]],
            PqlSays.From => L["From …"],
            PqlSays.NotKnownHere => L["Not known here"],

            PqlSays.WhatTheSignMeans => WhatTheSignMeans(line.Pql[0], line.Pql[1]),
            PqlSays.TheAnswer =>
                $"{WordsOf(line.Pql[0]).Name}: {(line.Pql[1] == "true" ? L["yes"] : L["no"])}",
            PqlSays.AnySingle => L["any Single"],
            PqlSays.AnyDouble => L["any Double"],
            PqlSays.AnyCoOp => L["any Co-op"],
            PqlSays.AnyOfAnOldName => L["Any {0}", line.Pql[0]],
            PqlSays.Known => L["known"],
            PqlSays.NotKnown => L["not known"],
            PqlSays.NotKnownYet => L["not known yet"],
            PqlSays.OnNeitherList => L["on neither list"],
            PqlSays.DoesNotCount => L["doesn’t count"],
            PqlSays.Nowhere => L["PQL: nowhere"],
            PqlSays.NothingChanged => L["PQL: nothing"],
            PqlSays.YouHaveNoneYet => L["you have none yet"],
            PqlSays.EndOfTheScale => WordsOf(line.Pql[0]).Highest,
            PqlSays.StartOfTheScale => WordsOf(line.Pql[0]).Lowest,
            PqlSays.TheYear => line.Pql[0],
            PqlSays.TheBadge => PqlBadgeWords.Of(line.Pql[0], L),
            PqlSays.TheChange => line.Pql[0] switch
            {
                "Uprated" => L["Its level went up"],
                "Downrated" => L["Its level came down"],
                _ => L["It had been gone"]
            },
            PqlSays.BothHaveToFit => L["both have to fit"],
            PqlSays.OneIsEnough => L["one of them is enough"],
            PqlSays.AllButWhatComesNext => L["all but what comes next"],
            PqlSays.TheseBelongTogether => L["these belong together"],
            PqlSays.ThatIsAllOfThem => L["that’s all of them"],
            PqlSays.OneMoreValue => L["one more value"],
            PqlSays.SaysTheSame => L["says the same"],
            PqlSays.ReadyNotPassed => L["{0} to {1}, not passed", line.Pql[0], line.Pql[1]],
            PqlSays.ReadyNotPlayedYet => L["New in {0}, not played yet", line.Pql[0]],
            PqlSays.ReadyOnTheToDoList => L["On your To Do list, not passed"],
            PqlSays.ReadyArcade => L["{0} to {1}, Arcade", line.Pql[0], line.Pql[1]],
            PqlSays.ReadyNewInThisMix => L["New in this mix"],
            PqlSays.ReadyWithTwists => L["{0} to {1} with {2}", line.Pql[0], line.Pql[1], line.Pql[2]],
            PqlSays.ReadyPassedOnXx => L["Passed on XX, not here yet"],
            PqlSays.ReadyUprated => L["Uprated on this mix"],
            PqlSays.ReadyFromBeforeExceed => L["From before Exceed"],
            _ => null
        };
    }

    private string WhatTheSignMeans(string field, string sign)
    {
        var words = WordsOf(field);
        return sign switch
        {
            "=" => words.HoldsSeveral ? L["has it"] : L["is"],
            "<>" => words.HoldsSeveral ? L["doesn’t have it"] : L["isn’t"],
            "in" => words.HoldsSeveral ? L["has one of these"] : L["one of these"],
            "notin" => words.HoldsSeveral ? L["has none of these"] : L["none of these"],
            "between" => L["from … to …"],
            ">" => words.More ?? L["PQL: more"],
            ">=" => L["this or {0}", words.More ?? L["PQL: more"]],
            "<" => words.Less ?? L["PQL: less"],
            "<=" => L["this or {0}", words.Less ?? L["PQL: less"]],
            "contains" => L["has this in it"],
            "notcontains" => L["doesn’t have it"],
            "like" => L["fits a pattern"],
            "notlike" => L["doesn’t fit it"],
            _ => ""
        };
    }
}
