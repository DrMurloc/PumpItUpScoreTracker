using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

internal sealed record Order(string Name, string Words, string? Down, string? Up, bool StartsDown)
{
    public bool TurnsRound => Down != null && Up != null;

    public static Order Of(Choice<string> choice, IStringLocalizer L)
    {
        var (down, up) = choice is { Down: null, Up: null } ? (L["highest first"].Value, L["lowest first"].Value) : (choice.Down, choice.Up);
        return new Order(choice.Value, choice.Words, down, up, up == null || (down != null && !choice.StartsUp));
    }

    public bool Is(SortBy sort) => Name.Equals(sort.Name, StringComparison.OrdinalIgnoreCase);

    public string WordsOf(bool down) => (down ? Down ?? Up : Up ?? Down)!;

    public string KeyOf(bool down) => $"{Name} {(down ? "down" : "up")}";
}
