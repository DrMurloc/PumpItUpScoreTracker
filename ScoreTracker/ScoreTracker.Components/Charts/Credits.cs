using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Components;

internal static class Credits
{
    private const string NoCredit = "Unknown";

    public static string? Known(Name? name) => name?.ToString() is { Length: > 0 } credit && credit != NoCredit ? credit : null;

    public static string? InOneLine(ChartItem item)
    {
        var words = string.Join(" · ", new[] { item.Note, Known(item.Chart.Song.Artist), Known(item.Chart.StepArtist) }.OfType<string>());
        return words.Length == 0 ? null : words;
    }

    public static string? Speed(Bpm? bpm, IStringLocalizer l)
    {
        if (bpm is not { } speed) return null;
        var (from, to) = (Whole(speed.Min), Whole(speed.Max));
        return from == to ? Math.Round(speed.Min, 2, MidpointRounding.AwayFromZero).ToString("0.##") : l["{0} to {1}", from, to];
    }

    public static RenderFragment Of(ChartItem item, IStringLocalizer l) => builder =>
    {
        var (artist, steps) = (Known(item.Chart.Song.Artist), Known(item.Chart.StepArtist));
        var speed = Speed(item.Chart.Song.Bpm, l) is { } bpm ? l["BPM {0}", bpm] : item.IsSortedByBpm ? l["BPM unknown"].Value : null;
        if ((artist ?? steps ?? speed) == null) return;
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "credits");
        if (artist != null)
        {
            builder.OpenElement(2, "span");
            builder.AddAttribute(3, "class", "song piu-clip");
            builder.AddAttribute(4, "translate", "no");
            builder.AddContent(5, artist);
            builder.CloseElement();
        }

        if (steps != null)
        {
            builder.OpenElement(6, "span");
            builder.AddAttribute(7, "class", "steps piu-clip");
            builder.OpenElement(8, "span");
            builder.AddAttribute(9, "class", "piu-hide");
            builder.AddContent(10, l["Charts: Steps by {0}", steps]);
            builder.CloseElement();
            builder.OpenElement(11, "span");
            builder.AddAttribute(12, "aria-hidden", "true");
            builder.AddAttribute(13, "translate", "no");
            builder.AddContent(14, steps);
            builder.CloseElement();
            builder.CloseElement();
        }

        if (speed != null)
        {
            builder.OpenElement(15, "span");
            builder.AddAttribute(16, "class", "bpm");
            builder.AddAttribute(17, "data-lit", item.IsSortedByBpm.When());
            builder.AddContent(18, speed);
            builder.CloseElement();
        }

        builder.CloseElement();
    };

    private static decimal Whole(decimal speed) => Math.Round(speed, MidpointRounding.AwayFromZero);
}
