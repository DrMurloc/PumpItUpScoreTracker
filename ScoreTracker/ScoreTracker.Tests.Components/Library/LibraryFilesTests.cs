using ScoreTracker.Components;
using ScoreTracker.Tests.ArchitectureTests;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LibraryFilesTests
{
    private const string Folder = "ScoreTracker/ScoreTracker.Components/wwwroot/";

    [Fact]
    public void EveryStylesheetAndScriptOfTheLibraryIsLoaded()
    {
        var files = SourceTree.Files().Where(f => f.StartsWith(Folder, StringComparison.Ordinal))
            .Where(f => Path.GetExtension(f) is ".css" or ".js").Select(f => f[Folder.Length..]);

        Assert.Equal(files.Order(), LibraryFiles.Styles.Concat(LibraryFiles.Scripts).Concat(LibraryFiles.ScriptsWhereTheirPartIs).Order());
    }
}
