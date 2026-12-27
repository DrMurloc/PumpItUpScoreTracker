namespace ScoreTracker.Web.Services.ToolCode;

public enum SampleLanguage
{
    CSharp,
    Java,
    Python,
    TypeScript
}

public static class SampleLanguages
{
    public static readonly IReadOnlyList<SampleLanguage> All = Enum.GetValues<SampleLanguage>();

    public static string Name(this SampleLanguage language) => language == SampleLanguage.CSharp ? "C#" : language.ToString();

    public static string Key(this SampleLanguage language) => language.ToString().ToLowerInvariant();

    public static SampleLanguage Of(string? key) => All.FirstOrDefault(language => language.Key() == key);
}
