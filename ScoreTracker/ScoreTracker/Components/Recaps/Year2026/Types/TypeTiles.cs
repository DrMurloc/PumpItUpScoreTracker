using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Types;

public sealed record TypeTile(PlayerType2026 Type, string Place, double Far);

public static class TypeTiles
{
    private const int Columns = 240;

    public static (int Rows, IReadOnlyDictionary<PlayerType2026, TypeTile> Tiles) InRows(
        IReadOnlyDictionary<PlayerType2026, string> names, IReadOnlyDictionary<PlayerType2026, int> players, int rows,
        double room, double size, double padding)
    {
        var needs = names.ToDictionary(n => n.Key, n => n.Value.Sum(WidthOf) * size + padding);
        List<Row>? filled;
        while ((filled = Filled(names.Keys.OrderByDescending(type => players.GetValueOrDefault(type)), needs, players, rows, room)) == null)
            rows++;
        return (rows, filled.OrderByDescending(row => players.GetValueOrDefault(row.Types[0]))
            .SelectMany((row, y) => Placed(row, y, needs, players, room)).ToDictionary(tile => tile.Type));
    }

    private static List<Row>? Filled(IEnumerable<PlayerType2026> types, IReadOnlyDictionary<PlayerType2026, double> needs,
        IReadOnlyDictionary<PlayerType2026, int> players, int rows, double room)
    {
        var filled = Enumerable.Range(0, rows).Select(_ => new Row()).ToList();
        foreach (var type in types)
        {
            var row = filled.Where(r => r.Width + needs[type] <= room).MinBy(r => r.Players);
            if (row == null) return null;

            row.Types.Add(type);
            row.Players += players.GetValueOrDefault(type);
            row.Width += needs[type];
        }

        return filled.Where(row => row.Types.Count > 0).ToList();
    }

    private static IEnumerable<TypeTile> Placed(Row row, int y, IReadOnlyDictionary<PlayerType2026, double> needs,
        IReadOnlyDictionary<PlayerType2026, int> players, double room)
    {
        var widths = Shared(row.Types, needs, players, room);
        var all = widths.Values.Sum();
        var order = y % 2 == 1 ? Enumerable.Reverse(row.Types).ToArray() : row.Types.ToArray();
        var x = 0d;
        for (var i = 0; i < order.Length; i++)
        {
            var from = Column(x / all);
            x += widths[order[i]];
            var to = i == order.Length - 1 ? Columns : Column(x / all);
            yield return new TypeTile(order[i], $"{y + 1}/{from + 1}/{y + 2}/{to + 1}",
                Math.Min(1, Math.Abs((from + to) / (Columns * 2d) - .77) * 1.4));
        }
    }

    private static Dictionary<PlayerType2026, double> Shared(IReadOnlyList<PlayerType2026> types,
        IReadOnlyDictionary<PlayerType2026, double> needs, IReadOnlyDictionary<PlayerType2026, int> players, double room)
    {
        var widths = new Dictionary<PlayerType2026, double>();
        var free = types;
        while (true)
        {
            var (sum, left) = (free.Sum(type => players.GetValueOrDefault(type)), room - widths.Values.Sum());
            var tight = free.Where(type => sum == 0 || left * players.GetValueOrDefault(type) / sum < needs[type]).ToArray();
            if (tight.Length == 0 || tight.Length == free.Count)
            {
                foreach (var type in free)
                    widths[type] = sum == 0 ? left / free.Count : left * players.GetValueOrDefault(type) / sum;
                return widths;
            }

            foreach (var type in tight) widths[type] = needs[type];
            free = free.Except(tight).ToArray();
        }
    }

    private static int Column(double share)
    {
        return (int)Math.Floor(share * Columns + .5);
    }

    private static double WidthOf(char letter)
    {
        return letter switch
        {
            >= '\u1100' => 1.05,
            'i' or 'j' or 'l' or '.' or ',' or '\'' or '!' or '|' => .23,
            'f' or 'r' or 't' or 'I' or '-' or ' ' => .3,
            'm' or 'w' or 'M' or 'W' => .64,
            >= 'A' and <= 'Z' => .48,
            _ => .42
        };
    }

    private sealed class Row
    {
        public List<PlayerType2026> Types { get; } = new();
        public int Players { get; set; }
        public double Width { get; set; }
    }
}
