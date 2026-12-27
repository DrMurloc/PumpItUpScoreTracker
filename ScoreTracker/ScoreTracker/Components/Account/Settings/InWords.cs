using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Web.Components.Account.Settings;

public static class InWords
{
    public static string ListOf(params string[] words)
    {
        return string.Join(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? "、" : ", ", words);
    }

    public static RenderFragment With(string words, RenderFragment part)
    {
        var around = words.Split("{0}");
        return builder =>
        {
            builder.AddContent(0, around[0]);
            builder.AddContent(1, part);
            builder.AddContent(2, around[1]);
        };
    }
}
