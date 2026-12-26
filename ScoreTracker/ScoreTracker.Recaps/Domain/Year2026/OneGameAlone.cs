using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class OneGameAlone
{
    private const int LinesOfACard = 3;
    private const int CoOpsToTell = 5;
    private const int ChartsOnTwoMixes = 5;

    public static RecapDeck Of(RecapDeck deck, TheirYear year, bool isNew, Morning morning)
    {
        return year.IsOnRiseAlone ? OnRiseAlone(deck, year, isNew) : OnPhoenixAlone(deck, year, isNew, morning);
    }

    private static RecapDeck OnPhoenixAlone(RecapDeck deck, TheirYear year, bool isNew, Morning morning)
    {
        var passed = HardestFirst.Of(year.Phoenix);
        var hardest = passed.FirstOrDefault();
        var ahead = AheadOfTheMost.WorthASlide(year.Phoenix, year.Year.Person, morning.BestPasses[MixEnum.Phoenix], false);
        var perfect = passed.Where(chart => chart.BestScore == RecapPlay.PerfectScore).ToArray();
        var best = passed.OrderByDescending(chart => chart.BestScore).ThenBy(chart => chart.Chart.FullName(), StringComparer.Ordinal).FirstOrDefault();
        return deck with
        {
            HardestPass = hardest == default ? null : new ScoreOnAMix(MixEnum.Phoenix, hardest.Chart.Id, hardest.BestScore!.Value),
            Ahead = ahead,
            Card = CardOf(MixEnum.Phoenix,
                hardest == default ? null : new Line(new PlainProof.HardestPass(hardest.Chart.Id, hardest.BestScore!.Value), hardest.Chart),
                ahead == null ? null : new Line(new PlainProof.AheadOf(ahead.People, ahead.Score.ChartId), year.Phoenix.PassedCharts[ahead.Score.ChartId].Chart),
                perfect switch
                {
                    { Length: > 1 } => new Line(new PlainProof.PerfectGames(perfect.Length), null),
                    [var only] => new Line(new PlainProof.PerfectGame(only.Chart.Id), only.Chart),
                    _ => best == default ? null : new Line(new PlainProof.BestScore(best.BestScore!.Value, best.Chart.Id), best.Chart)
                },
                year.PassedOnPhoenix > 0 ? new Line(new PlainProof.ChartsPassedOnPhoenix(year.PassedOnPhoenix), null) : null),
            More = DoorsOf(year),
            Next = isNew ? WhatComesNext.ImportAfterEverySession : WhatComesNext.Phoenix2
        };
    }

    private static RecapDeck OnRiseAlone(RecapDeck deck, TheirYear year, bool isNew)
    {
        var next = isNew && !year.HasEverPlayedOnAPad ? WhatComesNext.KeepTheWatcherOpen : WhatComesNext.Phoenix2;
        if (deck.Rise is not { } rise) return deck with { Card = CardOf(MixEnum.Rise, PassedOnRise(year)), Next = next };

        var charts = year.OnAKeyboard.SelectMany(mix => mix.PassedCharts.Values.Select(passed => (mix.Mix, passed.Chart)))
            .ToDictionary(chart => (chart.Mix, chart.Chart.Id), chart => chart.Chart);
        var hardest = rise.Hardest;
        return deck with
        {
            HardestPass = new ScoreOnAMix(hardest.Mode, hardest.ChartId, hardest.Score),
            Rise = rise.TopScores > 0 || rise.HandsAgainstFeet() != null ? rise : null,
            Card = CardOf(MixEnum.Rise,
                rise switch
                {
                    { TopScores: 0 } => null,
                    { TopScores: 1, HardestTopScores: [{ Score: var only }] } => new Line(
                        new PlainProof.TopScoreOnRise(only.ChartId, only.Score) { Mix = only.Mode }, charts[(only.Mode, only.ChartId)]),
                    _ => new Line(new PlainProof.TopScoresOnRise(rise.TopScores), null)
                },
                new Line(new PlainProof.HardestPass(hardest.ChartId, hardest.Score) { Mix = hardest.Mode }, charts[(hardest.Mode, hardest.ChartId)]),
                rise.PerfectGames > 1 ? new Line(new PlainProof.PerfectGames(rise.PerfectGames), null) : null,
                AlmostPerfect(year), PassedOnRise(year)),
            Next = next
        };
    }

    private static Line? AlmostPerfect(TheirYear year)
    {
        return year.OnAKeyboard.SelectMany(mix => mix.Plays.Select(play => (mix.Mix, Play: play)))
            .Where(run => run.Play is { IsBroken: false, Judgements: { Misses: 1, Bads: 0 } })
            .OrderByDescending(run => run.Play.Judgements!.NoteCount).ThenBy(run => run.Play.Chart.FullName(), StringComparer.Ordinal)
            .Select(run => new Line(new PlainProof.OwesYouOne(run.Play.Chart.Id, run.Play.Judgements!.NoteCount) { Mix = run.Mix }, run.Play.Chart))
            .FirstOrDefault();
    }

    private static Line? PassedOnRise(TheirYear year)
    {
        return year.ChartsOnRise > 0 ? new Line(new PlainProof.ChartsPassedOnRise(year.ChartsOnRise), null) : null;
    }

    private static CardSlide CardOf(MixEnum mix, params IEnumerable<Line?> lines)
    {
        var songs = new HashSet<Name>();
        return new CardSlide(lines.OfType<Line>().Where(line => line.Chart == null || songs.Add(line.Chart.Song.WithoutItsCut()))
            .Take(LinesOfACard).Select(line => (PlainProof)line.Proof)
            .Select(proof => (Proof)(proof.Mix == MixEnum.Phoenix2 ? proof with { Mix = mix } : proof)).ToArray());
    }

    private static MoreSlide? DoorsOf(TheirYear year)
    {
        var phoenix = year.Phoenix;
        var coOps = phoenix.PassedCharts.Values.Count(passed => TheirCoOps.IsACoOp(passed.Chart));
        var onXxToo = BehindTheDoors.PassedOnXxToo(year.Year.Player, phoenix);
        return coOps >= CoOpsToTell && onXxToo.Count >= ChartsOnTwoMixes
            ? new MoreSlide([
                new MoreDoor.WhosGotPlayer2(coOps),
                new MoreDoor.ThirdCabinetsTheCharm(onXxToo.Count) { Newest = MixEnum.Phoenix, Best = BehindTheDoors.TheBestOf(onXxToo, null, phoenix) }
            ])
            : null;
    }
}
