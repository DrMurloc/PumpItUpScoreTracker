namespace ScoreTracker.ChartIntelligence.Domain;

internal static class PassPeerWeights
{
    public static readonly TimeSpan ActivityWindow = TimeSpan.FromDays(120);

    public static int For(int folderLevel, double competitiveLevel, bool isActive)
    {
        var offset = (int)Math.Floor(competitiveLevel) - folderLevel;
        return offset switch
        {
            -3 when isActive => 7,
            -2 when isActive => 6,
            -1 when isActive => 5,
            0 when isActive => 4,
            1 => 1,
            2 => 2,
            3 => 3,
            _ => 0
        };
    }
}
