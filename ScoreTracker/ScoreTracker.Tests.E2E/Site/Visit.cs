namespace ScoreTracker.Tests.E2E.Site;

public enum Who
{
    TheOwnerOnADesktop,
    APlayerOnAPhone,
    SomebodySignedOutOnAPhone
}

public sealed record Visit(string Page, Who Who)
{
    private static readonly string[] ForADesktopAlone = ["/Admin", "/Components", "/Dev/"];

    private bool IsForADesktop => ForADesktopAlone.Any(start => Page.StartsWith(start, StringComparison.Ordinal));

    public bool IsOnAPhone => Who != Who.TheOwnerOnADesktop && !IsForADesktop;

    public bool FoldsUp => Who == Who.TheOwnerOnADesktop && !IsForADesktop;

    public override string ToString() => $"{Page} as {Who}";
}
