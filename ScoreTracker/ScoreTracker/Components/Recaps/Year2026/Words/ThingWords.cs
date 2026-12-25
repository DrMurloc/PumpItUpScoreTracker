using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Words;
using ScoreTracker.Web.Components.Recaps.Year2026.Things;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Words;

public static class ThingWords
{
    public static Sentence NameOf(this IStringLocalizer<App> L, Thing thing, RecapPerson holder)
    {
        return thing switch
        {
            { Type: { } type } => new Sentence(L.NameOf(type)),
            { Year: { } year } => new Sentence(L.NameOf(year)),
            { Badge: { } badge } => L.NameOf(badge, holder),
            _ => new Sentence(L.NameOf(thing.Achievement!.Value))
        };
    }

    public static string MeaningOf(this IStringLocalizer<App> L, Thing thing)
    {
        return thing switch
        {
            { Type: { } type } => L.MeaningOf(type),
            { Year: { } year } => L.MeaningOf(year),
            { Badge: { } badge } => L.MeaningOf(badge),
            _ => L.MeaningOf(thing.Achievement!.Value)
        };
    }

    public static string KindOf(this IStringLocalizer<App> L, Thing thing)
    {
        return thing switch
        {
            { Type: not null } => L["Recap: Type"],
            { Year: not null } => L["Kind of year"],
            { Badge: not null } => L["Badge"],
            _ => L["Achievement"]
        };
    }

    public static Sentence OutOf(this IStringLocalizer<App> L, Thing thing)
    {
        return new Sentence(thing.IsAmongPlayersOfRise ? L["of {0} Rise players"] : L["of {0} players"], thing.Of);
    }
}
