namespace ScoreTracker.Web.Components.Recaps.Parts;

public sealed record Sign(string Id, (double Left, double Top, double Right, double Bottom) Reach, string Art)
{
    public const int Side = 64;

    public Sign(string id, string art) : this(id, (0, 0, Side, Side), art)
    {
        LiesOnACoin = true;
    }

    public bool LiesOnACoin { get; }

    public double Width => Reach.Right - Reach.Left;

    public double Height => Reach.Bottom - Reach.Top;

    public double LongerSide => Math.Max(Width, Height);
}
