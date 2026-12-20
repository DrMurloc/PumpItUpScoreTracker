namespace ScoreTracker.Catalog.Contracts;

public static class IdentityClaimKeys
{
    public const string QuarterDouble = "Quarter Double";
    public const string HalfDouble = "Half-Double";
    public const string Wide = "Wide";
    public const string Twistless = "Twistless";
    public const string TwistHeavy = "Twist-heavy";
    public const string VeryFast = "Very Fast";
    public const string VerySlow = "Very Slow";

    public const string HoldHeavy = "Hold-heavy";

    public const string FewHolds = "Few Holds";

    public const string LongestRun = "Longest run";

    public static bool IsGeometryClaim(string badge)
    {
        return badge is QuarterDouble or HalfDouble or Wide or Twistless or TwistHeavy
            or VeryFast or VerySlow or HoldHeavy or FewHolds;
    }
}
