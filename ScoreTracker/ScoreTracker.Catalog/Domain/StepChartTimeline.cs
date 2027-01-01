using System.Globalization;

namespace ScoreTracker.Catalog.Domain;

internal static class StepChartTimeline
{
    public static StepChartData? Build(StepFileDocument document, StepChartBlock chart)
    {
        var notes = chart.Tags.Get("NOTES");
        if (string.IsNullOrWhiteSpace(notes)) return null;
        var panels = PanelLayout(chart.StepsType);
        if (panels == null) return null;

        var offset = ParseDecimal(Tag(document, chart, "OFFSET")) ?? 0m;
        var bpms = BeatMap("BPMS");
        var stops = BeatMap("STOPS");
        var delays = BeatMap("DELAYS");
        var warps = BeatMap("WARPS");
        var tickCounts = BeatMap("TICKCOUNTS");

        var supported = bpms.Length > 0 && bpms.All(b => b.Value > 0) &&
                        stops.All(s => s.Value >= 0) && delays.All(d => d.Value >= 0) &&
                        warps.All(w => w.Value >= 0);

        var (rows, holds) = ReadNotes(notes, panels.Value.Columns, panels.Value.Offset);
        if (!supported)
            return new StepChartData(panels.Value.Total, false, rows, holds,
                Array.Empty<StepTick>());

        var skipped = new Warps(warps);
        rows = rows.Where(r => !skipped.Cover(r.Beat)).ToList();
        holds = holds.Where(h => !skipped.Cover(h.StartBeat)).ToList();
        var tickBeats = TickBeats(holds, tickCounts);

        var map = new TempoMap(offset, bpms, stops, delays, skipped);
        foreach (var row in rows) row.Time = map.TimeAt(row.Beat);
        foreach (var hold in holds)
        {
            hold.StartTime = map.TimeAt(hold.StartBeat);
            hold.EndTime = map.TimeAt(hold.EndBeat);
        }

        var ticks = tickBeats
            .Select(t => new StepTick(t.Item1, map.TimeAt(t.Item1), t.Item2))
            .ToArray();

        return new StepChartData(panels.Value.Total, true, rows, holds, ticks);

        KeyValuePair<decimal, decimal>[] BeatMap(string name) => ParseBeatMap(Tag(document, chart, name), name);
    }

    private static string? Tag(StepFileDocument document, StepChartBlock chart, string name)
    {
        return chart.Tags.Get(name) ?? document.SongTags.Get(name);
    }

    private static (int Columns, int Offset, int Total)? PanelLayout(string stepsType)
    {
        return stepsType.ToLowerInvariant() switch
        {
            "pump-single" => (5, 0, 5),
            "pump-double" or "pump-couple" or "pump-routine" => (10, 0, 10),
            "pump-halfdouble" => (6, 2, 10),
            _ => null
        };
    }

    private static (List<StepRow> Rows, List<StepHold> Holds) ReadNotes(string notes, int columns, int offset)
    {
        var rows = new List<StepRow>();
        var holds = new List<StepHold>();
        var open = new StepHold?[columns];

        var m = -1;
        foreach (var range in notes.AsSpan().Split(','))
        {
            m++;
            var measure = notes.AsSpan()[range];
            var lines = 0;
            foreach (var each in measure.Split('\n'))
                if (!measure[each].IsWhiteSpace()) lines++;

            var r = -1;
            foreach (var each in measure.Split('\n'))
            {
                var line = measure[each].Trim();
                if (line.IsEmpty) continue;
                r++;
                var beat = m * 4m + r * 4m / lines;
                var mask = 0;
                for (var c = 0; c < columns && c < line.Length; c++)
                {
                    var panel = c + offset;
                    switch (line[c])
                    {
                        case '1':
                            mask |= 1 << panel;
                            break;
                        case '2':
                        case '4':
                            mask |= 1 << panel;
                            var hold = new StepHold(panel, beat);
                            open[c] = hold;
                            holds.Add(hold);
                            break;
                        case '3':
                            if (open[c] is { } opened)
                            {
                                opened.EndBeat = beat;
                                open[c] = null;
                            }

                            break;
                    }
                }

                if (mask != 0) rows.Add(new StepRow(beat, mask));
                OneStepFile.Allow(Math.Max(rows.Count, holds.Count), "steps");
            }
        }

        foreach (var hold in holds)
            if (hold.EndBeat < hold.StartBeat)
                hold.EndBeat = hold.StartBeat;

        return (rows, holds);
    }

    private static List<(decimal Beat, int Panel)> TickBeats(IReadOnlyList<StepHold> holds,
        IReadOnlyList<KeyValuePair<decimal, decimal>> tickCounts)
    {
        var ticks = new List<(decimal, int)>();
        var changes = tickCounts.Select(change => change.Key).ToArray();
        foreach (var hold in holds)
        {
            var beat = hold.StartBeat;
            while (beat <= hold.EndBeat)
            {
                var count = CountOf(changes, beat) is > 0 and var at ? (int)tickCounts[at - 1].Value : 0;
                if (count <= 0) break;
                var step = 1m / count;
                var gridded = Math.Ceiling(beat / step) * step;
                if (gridded > hold.EndBeat) break;
                ticks.Add((gridded, hold.Panel));
                OneStepFile.Allow(ticks.Count, "hold ticks");
                beat = gridded + step;
            }
        }

        return ticks;
    }

    private static int CountOf(decimal[] inOrder, decimal beat, bool withTheBeat = true)
    {
        var (from, to) = (0, inOrder.Length);
        while (from < to)
        {
            var middle = (from + to) / 2;
            if (inOrder[middle] < beat || withTheBeat && inOrder[middle] == beat) from = middle + 1;
            else to = middle;
        }

        return from;
    }

    private static decimal[] SumsOf(IEnumerable<decimal> values, decimal start = 0)
    {
        var sums = new List<decimal> { start };
        foreach (var value in values) sums.Add(sums[^1] + value);
        return sums.ToArray();
    }

    private static KeyValuePair<decimal, decimal>[] ParseBeatMap(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) return [];
        var pairs = new List<KeyValuePair<decimal, decimal>>();
        foreach (var range in value.AsSpan().Split(','))
        {
            var part = value.AsSpan()[range];
            var eq = part.IndexOf('=');
            if (eq < 0) continue;
            if (!decimal.TryParse(part[..eq].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture,
                    out var beat) ||
                !decimal.TryParse(part[(eq + 1)..].Trim(), NumberStyles.Number | NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out var number)) continue;
            pairs.Add(new KeyValuePair<decimal, decimal>(beat, number));
            OneStepFile.Allow(pairs.Count, $"entries in its {name}");
        }

        return pairs.OrderBy(p => p.Key).ToArray();
    }

    private static decimal? ParseDecimal(string? value)
    {
        return decimal.TryParse(value, NumberStyles.Number | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private sealed class Warps
    {
        private readonly decimal[] _starts;
        private readonly decimal[] _ends;
        private readonly decimal[] _startsOfThoseBegun;
        private readonly decimal[] _startsOfThoseOver;
        private readonly decimal[] _lengthsOfThoseOver;

        public Warps(IReadOnlyList<KeyValuePair<decimal, decimal>> warps)
        {
            _starts = warps.Select(w => w.Key).ToArray();
            _startsOfThoseBegun = SumsOf(_starts);
            var byEnd = warps.OrderBy(w => w.Key + w.Value).ToArray();
            _ends = byEnd.Select(w => w.Key + w.Value).ToArray();
            _startsOfThoseOver = SumsOf(byEnd.Select(w => w.Key));
            _lengthsOfThoseOver = SumsOf(byEnd.Select(w => w.Value));
        }

        public bool Cover(decimal beat) => CountOf(_starts, beat) > CountOf(_ends, beat);

        public decimal Before(decimal beat)
        {
            var (begun, over) = (CountOf(_starts, beat), CountOf(_ends, beat));
            return _lengthsOfThoseOver[over] + (begun - over) * beat - (_startsOfThoseBegun[begun] - _startsOfThoseOver[over]);
        }
    }

    private sealed class TempoMap
    {
        private readonly KeyValuePair<decimal, decimal>[] _bpms;
        private readonly decimal[] _changes;
        private readonly Pauses _delays;
        private readonly Pauses _stops;
        private readonly decimal[] _times;
        private readonly Warps _warps;

        public TempoMap(decimal offset, KeyValuePair<decimal, decimal>[] bpms,
            IReadOnlyList<KeyValuePair<decimal, decimal>> stops, IReadOnlyList<KeyValuePair<decimal, decimal>> delays, Warps warps)
        {
            (_bpms, _warps) = (bpms, warps);
            _changes = bpms.Select(b => b.Key).ToArray();
            _times = SumsOf(bpms.SkipLast(1).Select((_, i) => TimeWithin(i, _changes[i + 1])), -offset);
            _stops = new Pauses(stops.Where(stop => !warps.Cover(stop.Key)).ToArray());
            _delays = new Pauses(delays.Where(delay => !warps.Cover(delay.Key)).ToArray());
        }

        public decimal TimeAt(decimal beat)
        {
            var last = CountOf(_changes, beat, false) - 1;
            var time = last < 0 ? _times[0] : _times[last] + TimeWithin(last, beat);
            return Math.Round(time + _stops.Before(beat, false) + _delays.Before(beat, true), 6);
        }

        private decimal TimeWithin(int tempo, decimal to)
        {
            var from = _changes[tempo];
            var span = to - from - (_warps.Before(to) - _warps.Before(from));
            return span > 0 ? span * 60m / _bpms[tempo].Value : 0;
        }

        private sealed class Pauses(KeyValuePair<decimal, decimal>[] pauses)
        {
            private readonly decimal[] _beats = pauses.Select(p => p.Key).ToArray();
            private readonly decimal[] _sums = SumsOf(pauses.Select(p => p.Value));

            public decimal Before(decimal beat, bool withTheBeat) => _sums[CountOf(_beats, beat, withTheBeat)];
        }
    }
}

internal sealed record StepChartData(
    int Panels,
    bool HasTimeline,
    IReadOnlyList<StepRow> Rows,
    IReadOnlyList<StepHold> Holds,
    IReadOnlyList<StepTick> Ticks);

internal sealed class StepRow
{
    public StepRow(decimal beat, int panelMask)
    {
        Beat = beat;
        PanelMask = panelMask;
    }

    public decimal Beat { get; }
    public int PanelMask { get; }
    public decimal Time { get; set; }
}

internal sealed class StepHold
{
    public StepHold(int panel, decimal startBeat)
    {
        Panel = panel;
        StartBeat = startBeat;
        EndBeat = -1;
    }

    public int Panel { get; }
    public decimal StartBeat { get; }
    public decimal EndBeat { get; set; }
    public decimal StartTime { get; set; }
    public decimal EndTime { get; set; }
}

internal sealed record StepTick(decimal Beat, decimal Time, int Panel);
