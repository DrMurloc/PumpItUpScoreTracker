namespace ScoreTracker.Storybook;

public static class ExampleFile
{
    public static string TextOf(Type example)
    {
        return Read($"{example.FullName}.razor");
    }

    public static string TextOf(string snippet)
    {
        return Read($"{typeof(ExampleFile).Namespace}.Examples.{snippet.Replace('/', '.')}.txt");
    }

    private static string Read(string resource)
    {
        using var file = typeof(ExampleFile).Assembly.GetManifestResourceStream(resource) ??
                         throw new FileNotFoundException($"{resource} isn't among the storybook's examples.");
        using var reader = new StreamReader(file);
        return reader.ReadToEnd().ReplaceLineEndings("\n").TrimEnd('\n');
    }
}
