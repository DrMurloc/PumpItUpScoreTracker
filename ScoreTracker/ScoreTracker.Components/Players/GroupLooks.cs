using System.Text.Encodings.Web;
using System.Text.Json;

namespace ScoreTracker.Components;

public static class GroupLooks
{
    private const string Looks = "data-looks";

    private static readonly JsonSerializerOptions AsItIs = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static IReadOnlyList<(T Look, IReadOnlyDictionary<string, object>? Whose)> Each<T>(this PlayerGroups? groups, Func<PlayerGroup?, T> look)
    {
        if (groups == null) return [(look(null), null)];
        var looks = groups.All.GroupBy(look, group => group.Id).ToArray();
        return looks.Length == 1 ? [(looks[0].Key, null)] : looks.Select(each => (each.Key, (IReadOnlyDictionary<string, object>?)groups.Only(each))).ToArray();
    }

    internal static IReadOnlyDictionary<string, object> Marked(this PlayerGroups? groups, Func<PlayerGroup?, (string Name, string? Value)[]> marks, IReadOnlyDictionary<string, object>? more = null)
    {
        var picked = groups?.All.FirstOrDefault(group => group.Id == groups.Picked) ?? groups?.Everybody;
        var drawn = more.With(marks(picked).Select(mark => (mark.Name, (object?)mark.Value)).ToArray());
        if (groups == null) return drawn;
        var looks = groups.All.GroupBy(group => JsonSerializer.Serialize(marks(group).ToDictionary(mark => mark.Name, mark => mark.Value), AsItIs), group => group.Id).ToArray();
        return looks.Length == 1 ? drawn : drawn.With((Looks, $"[{string.Join(',', looks.Select(look => $"[\"{string.Join(' ', look)}\",{look.Key}]"))}]"));
    }
}
