namespace ScoreTracker.Web.Components.Recaps.Year2026.Doors;

public sealed record LightStick(double Leans, double LitUpTo)
{
    private const int AllAFistHolds = 9;
    private const double WorthShowing = .14;
    private const double Bottom = 206;
    private const double Top = 64;

    public bool IsPartlyLit => LitUpTo > Top;

    public static IReadOnlyList<LightStick> For(double times)
    {
        var whole = Math.Min(AllAFistHolds, (int)Math.Floor(times + .05));
        var part = times < AllAFistHolds && times - whole > WorthShowing ? times - whole : 0;
        var sticks = whole + (part > 0 ? 1 : 0);
        var apart = sticks < 2 ? 0 : Math.Min(26, 100d / (sticks - 1));
        return Enumerable.Range(0, sticks).Reverse().Select(i => new LightStick((i - (sticks - 1) / 2d) * apart,
            part > 0 && i == sticks - 1 ? Bottom - (Bottom - Top) * part : Top)).ToArray();
    }
}
