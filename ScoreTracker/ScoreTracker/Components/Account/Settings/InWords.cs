using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Web.Components.Account.Settings;

public static class InWords
{
    public static string ListOf(params string[] words)
    {
        return string.Join(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? "、" : ", ", words);
    }

    public static RenderFragment With(string words, params RenderFragment[] parts)
    {
        var pieces = words.Split('{', '}');
        return builder =>
        {
            for (var at = 0; at < pieces.Length; at++)
                if (at % 2 == 0) builder.AddContent(0, pieces[at]);
                else builder.AddContent(1, parts[int.Parse(pieces[at], CultureInfo.InvariantCulture)]);
        };
    }
}
