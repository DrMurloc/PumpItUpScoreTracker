using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Times : ComponentBase
{
    public static readonly DateTimeOffset AlreadyTomorrowInSeoul = At("2026-10-20T23:30:00Z");
    public static readonly DateTimeOffset JustBeforeMidnightInSeoul = At("2026-10-20T14:50:00Z");
    public static readonly DateTimeOffset NewYearInSeoul = At("2026-12-31T15:30:00Z");
    public static readonly DateTimeOffset BeforeTheHolidays = At("2026-12-20T12:00:00Z");
    public static readonly DateTimeOffset ANightBeforeTheBoardsDayTurns = At("2026-11-26T03:00:00Z");
    public static readonly DateTimeOffset Closes = At("2026-10-23T12:00:00Z");

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        foreach (var language in new[] { "en", "ko", "fr", "pt-BR" })
            builder.AddContent(0, Draw.Box($"section lang={language}", Draw.All(
                One(language, "late", AlreadyTomorrowInSeoul, TimeStyle.Date), One(language, "exact", AlreadyTomorrowInSeoul, TimeStyle.DateTime), One(language, "clock", AlreadyTomorrowInSeoul, TimeStyle.Clock),
                One(language, "midnight", JustBeforeMidnightInSeoul, TimeStyle.Ago), One(language, "new-year", NewYearInSeoul, TimeStyle.Date), One(language, "holidays", BeforeTheHolidays, TimeStyle.Ago),
                One(language, "season", At("2026-10-01T00:00:00-05:00"), TimeStyle.Day), One(language, "range", At("2026-12-28T00:00:00Z"), TimeStyle.Day, ("Until", At("2027-01-03T00:00:00Z"))),
                One(language, "closes", Closes, TimeStyle.Left, ("Ends", "Closed")), One(language, "updated", AlreadyTomorrowInSeoul, TimeStyle.Ago, ("Prefix", "Updated {0}")), One(language, "sentence", AlreadyTomorrowInSeoul, TimeStyle.Date, ("Prefix", "It’s from {0}.")),
                One(language, "night", ANightBeforeTheBoardsDayTurns, TimeStyle.InWeek), One(language, "morning", ANightBeforeTheBoardsDayTurns.AddHours(2), TimeStyle.InWeek), One(language, "monday", ANightBeforeTheBoardsDayTurns.AddDays(-2), TimeStyle.InWeek))));
    }

    private static DateTimeOffset At(string moment) => DateTimeOffset.Parse(moment);

    private static RenderFragment One(string language, string id, DateTimeOffset at, TimeStyle style, params (string, object?)[] more) =>
        Draw.Box("p", Draw.Part<Time>([("At", at), ("As", style), ("id", $"{language}-{id}"), .. more]));
}
