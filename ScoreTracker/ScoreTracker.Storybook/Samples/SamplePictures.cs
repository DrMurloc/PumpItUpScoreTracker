namespace ScoreTracker.Storybook;

public static class SamplePictures
{
    public const string DidNotCome = "#gone";

    private const string Sign = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 40 40'><rect width='40' height='40' fill='rgb(36 19 56)'/><path d='M8 26 20 14l12 12' fill='none' stroke='rgb(255 179 71)' stroke-width='6' stroke-linecap='round' stroke-linejoin='round'/><path d='M8 34h24' stroke='rgb(109 227 255)' stroke-width='4' stroke-linecap='round'/></svg>";

    public static readonly string OfATool = $"data:image/svg+xml,{Uri.EscapeDataString(Sign)}";
    public static readonly string ThatIsGone = OfATool + DidNotCome;
}
