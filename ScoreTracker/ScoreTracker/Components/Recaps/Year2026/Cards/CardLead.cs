using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Words;
using ScoreTracker.Web.Components.Recaps.Year2026.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Cards;

public sealed record CardLead(string Name, Sign Sign, Sentence Line, string LeadsTo, WhatHappened? Other)
{
    public bool IsTheDebut => Sign == SignArt.KindsOfYear[KindOfYear2026.TheDebut];

    public static CardLead Of(YearSlide year, TypeSlide? type, IStringLocalizer<App> L)
    {
        return type is { Habits: [var habit, ..] } led && led.Type != PlayerType2026.WildCard
            ? new CardLead(Typeset(L.NameOf(led.Type)), SignArt.Types[led.Type],
                new Sentence(L.BehindTheTypeOnTheCard(habit.Proof.Badge)), "sh-type", year.What)
            : new CardLead(Typeset(L.NameOf(year.What.Kind)), SignArt.KindsOfYear[year.What.Kind], L.OnTheCard(year.What), "sh-year", null);
    }

    private static string Typeset(string name)
    {
        return RecapWords.Typeset(name).Replace(RecapWords.WordMayBreak.ToString(), string.Empty);
    }
}
