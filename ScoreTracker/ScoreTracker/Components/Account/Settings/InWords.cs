using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Web.Components.Account.Settings;

public static class InWords
{
    public static string ListOf(params string[] words)
    {
        return string.Join(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? "、" : ", ", words);
    }

    public static string AllOf(IStringLocalizer<App> l, params string[] words)
    {
        return words.Length < 2 ? ListOf(words) : l["Account: {0} and {1}", ListOf(words[..^1]), words[^1]];
    }

    public static RenderFragment AName(string name)
    {
        return builder =>
        {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "translate", "no");
            builder.AddContent(2, name);
            builder.CloseElement();
        };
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
