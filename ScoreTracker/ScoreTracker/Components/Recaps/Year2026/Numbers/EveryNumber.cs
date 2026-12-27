using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps.Words;
using ScoreTracker.Web.Components.Recaps.Year2026.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public sealed class EveryNumber(NumbersSlide slide, OpenedRecap recap, IStringLocalizer<App> L)
{
    private const int MixesOnALineOfTheirOwn = 6;
    private const int MixesBeforeTheOthers = 5;
    private const int MinutesOfAnHour = 60;

    private readonly RecapWords _words = recap.Words;

    public IReadOnlyList<GroupOfNumbers> InGroups()
    {
        return new[] { Mixes(), Judgments(), Time(), Grades(), Plates(), Levels(), Months(), TheRest() }.OfType<GroupOfNumbers>().ToArray();
    }

    private GroupOfNumbers Mixes()
    {
        var lines = slide.Mixes.Count > MixesOnALineOfTheirOwn
            ? slide.Mixes.Take(MixesBeforeTheOthers).Select(mix => ALine(RecapWords.NameOf(mix.Mix), [mix]))
                .Append(ALine(_words.Plain(L["{0} others"], SaidValue.Few(slide.Mixes.Count - MixesBeforeTheOthers)), slide.Mixes.Skip(MixesBeforeTheOthers)))
            : slide.Mixes.Select(mix => ALine(RecapWords.NameOf(mix.Mix), [mix]));
        var areMany = slide.Mixes.Count > 1;
        return new MixesInNumbers(areMany ? L["Recap: Mixes"] : L["Recap: Mix"], L["Recap: Plays"], L["Recap: Steps"], L["Play time"], lines.ToArray(),
            areMany ? ALine(recap.Edition.Key, slide.Mixes) : null);
    }

    private MixOnALine ALine(string name, IEnumerable<MixInNumbers> together)
    {
        var mixes = together.ToArray();
        var (steps, minutes) = (mixes.Sum(mix => mix.Steps), mixes.Sum(mix => mix.Minutes));
        return new MixOnALine(name, _words.Count(mixes.Sum(mix => mix.Plays)), steps > 0 ? _words.Count(steps) : string.Empty,
            minutes > 0 ? Lasting(minutes) : null);
    }

    private GroupOfNumbers? Judgments()
    {
        if (slide.Judged is not { } judged) return null;

        var from = judged.Plays < slide.Plays()
            ? _words.Plain(L["{0} of {1} plays"], judged.Plays, slide.Plays())
            : _words.Plain(judged.Plays == 1 ? L["Recap: {0} play"] : L["Recap: {0} plays"], judged.Plays);
        return new JudgmentsInNumbers(L["Judgments"], from, OneJudgment.In(judged, L).Select(judgment => new JudgmentOnALine(judgment.Name,
            _words.Count(judgment.Count), _words.Percent(judgment.Count / (double)Math.Max(1, judged.Steps()), 1), judgment.Count)).ToArray(),
            new LineOfNumbers(L["Recap: Steps"], _words.Count(judged.Steps())));
    }

    private GroupOfNumbers? Time()
    {
        if (slide.Time is not { } time) return null;

        return new LinesOfNumbers("time", L["Time"], slide.Mixes.Count > 1 ? L["On every mix"] : string.Empty, new[]
        {
            time.Plays < slide.Plays() ? new LineOfNumbers(L["Plays with a date"], _words.Count(time.Plays)) : null,
            time.Days is { } days ? new LineOfNumbers(L["Recap: Days"], _words.Count(days)) : null,
            new LineOfNumbers(L["Sessions"], _words.Count(time.Sessions)),
            time.MinutesAtTheArcade is { } minutes ? new LineOfNumbers(L["At the arcade"], Lasting(minutes)) : null,
            time.LongestSession is { } longest
                ? new LineOfNumbers(L["Longest session"], Lasting(longest.Minutes))
                    { About = longest.Plays > 1 ? new Sentence(L["{0} plays, {1} steps"], longest.Plays, longest.Steps) : null }
                : null,
            time.DayWithTheMostSteps is { } day
                ? new LineOfNumbers(L["Most steps in a day"], _words.Count(day.Steps)) { About = new Sentence("{0}", day.Day) }
                : null
        }.OfType<LineOfNumbers>().ToArray());
    }

    private GroupOfNumbers? Grades()
    {
        return ASpread("grades", L["Recap: Letter grades"], Passes(slide.Grades.Values.Sum()),
            slide.Grades.OrderByDescending(grade => grade.Key).Select(grade => (grade.Key.GetName(), grade.Value)));
    }

    private GroupOfNumbers? Plates()
    {
        return ASpread("plates", L["Plates"], Passes(slide.Plates.Values.Sum()),
            slide.Plates.OrderByDescending(plate => plate.Key).Select(plate => (L.NameOf(plate.Key, slide.PlatesOf), plate.Value)));
    }

    private GroupOfNumbers? Months()
    {
        return ASpread("months", L["Recap: Months"], L["Recap: Plays"], (slide.Time?.Months ?? []).Select(month =>
            (_words.Plain("{0}", SaidValue.MonthOf(new DateOnly(recap.Edition.From.Year, month.Month, 1))), month.Plays)));
    }

    private static GroupOfNumbers? ASpread(string id, string name, string says, IEnumerable<(string, int)> lines)
    {
        var all = lines.ToArray();
        return all.Length > 0 ? new SpreadOfNumbers(id, name, says, all) : null;
    }

    private GroupOfNumbers? Levels()
    {
        var kinds = new (ChartType Type, string Name)[]
            {
                (ChartType.Single, L["Singles"]), (ChartType.Double, L["Doubles"]), (ChartType.HalfDouble, L["Half-doubles"])
            }.Where(kind => slide.Levels.ContainsKey(kind.Type))
            .Select(kind => new PlaysOfAKind(kind.Name, slide.Levels[kind.Type], _words.Count(slide.Levels[kind.Type].Values.Sum()))).ToArray();
        return kinds.Length > 0 ? new LevelsInNumbers(L["Levels"], kinds, L["Recap: Plays"], CoOps().SingleOrDefault()) : null;
    }

    private GroupOfNumbers TheRest()
    {
        var combo = slide.LongestCombo is { } longest
            ? new LineOfNumbers(L["Longest combo"], _words.Count(longest.Combo))
                { About = recap.ChartOn(longest.Mix, longest.ChartId) is { } chart ? new Sentence("{0}", chart) : null }
            : null;
        return new LinesOfNumbers("rest", L["The rest"], string.Empty,
        [
            .. combo == null ? Array.Empty<LineOfNumbers>() : [combo], .. Some(L["No Bads, no Misses"], slide.WithoutABadOrAMiss),
            .. Some(L["Average pass"], slide.AverageScore() ?? 0), .. Some(L["All your passes, added up"], slide.Points)
        ])
        {
            OnTheLeft =
            [
                .. Some(L["Songs"], slide.Songs), .. Some(L["Recap: Charts"], slide.Charts), .. Some(L["Artists"], slide.Artists),
                .. Some(L["Step artists"], slide.StepArtists), .. slide.Levels.Count == 0 ? CoOps() : []
            ],
            OnTheRight =
            [
                .. Some(L["Recap: Passes"], slide.Passes), .. Some(L["Fails"], slide.Fails()), .. Some(L["Perfect Games"], slide.PerfectGames),
                .. slide.AverageLevel() is { } level ? new[] { new LineOfNumbers(L["Average level"], _words.OneDecimal(level)) } : []
            ]
        };
    }

    private IEnumerable<LineOfNumbers> CoOps()
    {
        return Some(L["Co-ops"], slide.CoOps);
    }

    private IEnumerable<LineOfNumbers> Some(string name, long count)
    {
        return count > 0 ? [new LineOfNumbers(name, _words.Count(count))] : [];
    }

    private string Passes(int count)
    {
        return _words.Plain(count == 1 ? L["Recap: {0} pass"] : L["Recap: {0} passes"], count);
    }

    private HoursAndMinutes Lasting(int minutes)
    {
        var (hours, left) = (minutes / MinutesOfAnHour, minutes % MinutesOfAnHour);
        var says = (hours, left) switch
        {
            (0, _) => new Sentence(L["{0} min"], left),
            (_, 0) => new Sentence(L["{0} h"], hours),
            _ => new Sentence(L["{0} h {1} min"], hours, left)
        };
        return new HoursAndMinutes(says, _words.Plain(says.Text, says.With));
    }
}
