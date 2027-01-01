using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

internal sealed class Trail
{
    public static readonly IReadOnlyList<MixEnum> Scale = Mixes.MainLine.Where(mix => !mix.HasTheOldScale()).ToArray();

    public Trail(Chart chart, IEnumerable<TrailStop> stops)
    {
        Chart = chart;
        Stops = stops.OrderBy(stop => stop.Mix.DisplayOrder()).ToArray();
        Old = Stops.Where(stop => stop.Mix.HasTheOldScale()).ToArray();
        Places = Scale.Select(mix => Stops.FirstOrDefault(stop => stop.Mix == mix)).ToArray();
        Newest = Stops.LastOrDefault(stop => !stop.Mix.IsBesideTheMainLine());
    }

    public Chart Chart { get; }

    public IReadOnlyList<TrailStop> Stops { get; }

    public IReadOnlyList<TrailStop> Old { get; }

    public IReadOnlyList<TrailStop?> Places { get; }

    public TrailStop? Newest { get; }

    public TrailStop On(MixEnum mix) => Stops.FirstOrDefault(stop => stop.Mix == mix) ?? Newest ?? Stops[^1];

    public Chart AsItWas(TrailStop stop) => Chart with { Mix = stop.Mix, Level = stop.Level, Slot = stop.Slot, PlayerCountOverride = Chart.PlayerCount };

    public string LevelOn(TrailStop stop) => Chart.Type == ChartType.CoOp ? $"×{Chart.PlayerCount}" : stop.Level.ToString();

    public IEnumerable<(TrailStop From, TrailStop To, int Place, bool AfterAGap)> Moves()
    {
        TrailStop? before = null;
        foreach (var (stop, place) in Places.Select((stop, place) => (stop, place)))
        {
            if (stop == null) continue;
            if (before != null && before.Level != stop.Level) yield return (before, stop, place, Places[place - 1] == null);
            before = stop;
        }
    }

    public RenderFragment Drawn(Size size, IStringLocalizer l) => builder =>
    {
        if (Newest != null)
        {
            builder.AddContent(0, new TrailLine(this, size).Drawn(l));
            return;
        }

        builder.OpenElement(1, "span");
        builder.AddAttribute(2, "class", "only");
        builder.AddAttribute(3, "aria-hidden", "true");
        builder.AddContent(4, TrailWords.OnlyOn(Stops, l));
        builder.CloseElement();
    };

    public string InWords(IStringLocalizer l)
    {
        if (Stops.Count == 0) return "";
        var first = Stops[0];
        var starts = Places.OfType<TrailStop>().FirstOrDefault();
        var path = (starts == null ? [] : new[] { starts }).Concat(Moves().Select(move => move.To)).ToArray();
        var bests = Stops.Where(stop => stop.Best != null).ToArray();
        return string.Join(". ", new[]
        {
            Stops.Count == 1 || Newest == null ? TrailWords.OnlyOn(Stops, l)
                : first.Mix.HasTheOldScale() ? l["First on {0} as {1}", first.Mix.GetShortName(), TrailWords.ThenOf(Chart, first, l)].Value : l["First on {0}", first.Mix.GetShortName()].Value,
            Stops.Count > 1 && Chart.Type != ChartType.CoOp && path.Length > (first.Mix.HasTheOldScale() ? 0 : 1) ? string.Join(", ", path.Select(stop => l["{0} on {1}", stop.Level, stop.Mix.GetShortName()].Value)) : null,
            WithoutIt().ToArray() is { Length: > 0 } gaps ? l["Missing on {0}", TrailWords.Mixes(gaps, l)].Value : null,
            Stops.Count > 1 && Newest is { } newest && newest.Mix != Scale[^1] ? l["Last on {0}", newest.Mix.GetShortName()].Value : null,
            bests.Length > 0 ? l["Your best: {0}", string.Join(", ", bests.Select(stop => TrailWords.BestOf(stop, l)))].Value : null
        }.OfType<string>());
    }

    private IEnumerable<MixEnum> WithoutIt()
    {
        var on = Places.Select((stop, place) => (stop, place)).Where(each => each.stop != null).Select(each => each.place).ToArray();
        return on.Length == 0 ? [] : Enumerable.Range(0, on[^1]).Skip(Old.Count > 0 ? 0 : on[0]).Where(place => Places[place] == null).Select(place => Scale[place]);
    }
}
