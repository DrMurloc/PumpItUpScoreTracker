namespace ScoreTracker.Tests.E2E.Storybook;

public enum Engine
{
    Chrome,
    Safari
}

public sealed record Opening(string Page, int Width, Engine Engine)
{
    public bool OnAPhone => Width < 700;

    public bool PressesKeys => OnAPhone == (Engine == Engine.Safari);

    public bool ReadsWords => Engine == Engine.Chrome;

    public bool IsWhole => Engine == Engine.Chrome && !OnAPhone;

    public override string ToString() => $"{Page} at {Width} pixels in {Engine}'s engine";
}
