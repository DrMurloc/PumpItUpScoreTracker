using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

public static partial class SongTitle
{
    public static string? CutOf(Song song, IStringLocalizer l) => song.Type switch
    {
        SongType.ShortCut => l["Short Cut"],
        SongType.FullSong => l["Full Song"],
        SongType.Remix => l["Remix"],
        _ => null
    };

    public static string InWords(Song song, IStringLocalizer l) => $"{Plain(song)} {CutOf(song, l)}".TrimEnd();

    public static RenderFragment WithItsCut(Song song, IStringLocalizer l) => builder =>
    {
        builder.AddContent(0, Plain(song));
        if (CutOf(song, l) is not { } cut) return;
        builder.AddContent(1, " ");
        builder.OpenElement(2, "small");
        builder.AddContent(3, cut);
        builder.CloseElement();
    };

    private static string Plain(Song song) => song.Type == SongType.Arcade ? song.Name : AtTheEnd().Replace(song.Name, "");

    [GeneratedRegex(@"(?<=\S)[\s\-(]+(?:SHORT CUT|FULL SONG|REMIX)[\s\-)]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AtTheEnd();
}
