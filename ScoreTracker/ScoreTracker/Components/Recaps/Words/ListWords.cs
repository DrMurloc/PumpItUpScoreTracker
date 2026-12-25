using Microsoft.Extensions.Localization;

namespace ScoreTracker.Web.Components.Recaps.Words;

public sealed record ListWords(string Comma, string And)
{
    public static ListWords In(IStringLocalizer<App> L)
    {
        return new ListWords(L["{0}, {1}"], L["{0} and {1}"]);
    }
}
