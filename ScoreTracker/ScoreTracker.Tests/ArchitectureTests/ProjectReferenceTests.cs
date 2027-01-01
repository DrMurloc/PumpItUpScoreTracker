using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ScoreTracker.CompositionRoot;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     The packages and references each project may have, read from the project files. <c>LayerDependencyTests</c>
///     holds SharedKernel, Domain and Application by what they were compiled against; this holds the rest. A new
///     package, or a reference against the order in docs/ARCHITECTURE.md, is a question for the owner, so a failure
///     here means ask first, not add the name.
/// </summary>
public sealed class ProjectReferenceTests
{
    private static readonly string[] VerticalPackages =
    {
        "MassTransit", "MassTransit.Abstractions", "MediatR", "Microsoft.Extensions.Caching.Memory",
        "Microsoft.Extensions.DependencyInjection.Abstractions", "Microsoft.Extensions.Logging.Abstractions"
    };

    private static readonly IReadOnlyDictionary<string, string[]> RemoteSystemPackages = new Dictionary<string, string[]>
    {
        ["ScoreTracker.Catalog"] = new[] { "Microsoft.Extensions.Http" },
        ["ScoreTracker.OfficialMirror"] = new[] { "HtmlAgilityPack", "Microsoft.Extensions.Http" },
        ["ScoreTracker.Operations"] = new[] { "Azure.Identity", "Microsoft.Extensions.Http" }
    };

    /// <summary>The projects each library the site is drawn with may reference. None of them takes a package.</summary>
    private static readonly IReadOnlyDictionary<string, string[]> LibraryReferences = new Dictionary<string, string[]>
    {
        ["ScoreTracker.Components"] = new[] { "ScoreTracker.SharedKernel" },
        ["ScoreTracker.Storybook"] = new[] { "ScoreTracker.Components" }
    };

    private const string Web = "ScoreTracker/ScoreTracker/";

    private static readonly string[] ReferencesApplication =
    {
        "ScoreTracker.CompositionRoot", "ScoreTracker.Data", "ScoreTracker.OfficialMirror", "ScoreTracker.Randomizer",
        "ScoreTracker.Tests"
    };

    private static readonly string[] ReferencesWeb =
    {
        "ScoreTracker.AppHost", "ScoreTracker.Tests.Api", "ScoreTracker.Tests.Components", "ScoreTracker.Tests.E2E"
    };

    private static readonly Regex DatabaseAccess = new(@"\bMicrosoft\.EntityFrameworkCore\b|\w*DbContext\b");

    private static readonly Lazy<IReadOnlyDictionary<string, Project>> Projects = new(() => SourceTree.Files()
        .Where(f => f.StartsWith("ScoreTracker/", StringComparison.Ordinal) &&
                    f.EndsWith(".csproj", StringComparison.Ordinal))
        .Select(Read).ToDictionary(p => p.Name));

    [Fact]
    public void AVerticalTakesNoPackageOfItsOwnUnlessItTalksToARemoteSystem()
    {
        var verticals = VerticalAssemblies.All().Select(a => a.GetName().Name!).ToArray();
        Assert.NotEmpty(verticals);
        AssertNone(verticals.SelectMany(name => Projects.Value[name].Packages
            .Except(VerticalPackages).Except(RemoteSystemPackages.GetValueOrDefault(name, Array.Empty<string>()))
            .Select(package => $"{name} takes {package}")));
    }

    [Fact]
    public void DataKnowsNothingOfTheWeb()
    {
        AssertNone(Projects.Value["ScoreTracker.Data"].Packages
            .Where(p => p.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) || p == "Microsoft.Extensions.Http")
            .Select(package => $"ScoreTracker.Data takes {package}"));
    }

    [Fact]
    public void ALibraryTheSiteIsDrawnWithTakesNoPackageAndKnowsOnlyTheProjectsListed()
    {
        AssertNone(UiSource.Libraries.Select(folder => Projects.Value[Path.GetFileName(folder.TrimEnd('/'))])
            .SelectMany(library => library.Packages.Where(p => p != "Microsoft.AspNetCore.App")
                .Select(package => $"{library.Name} takes {package}")
                .Concat(library.References.Except(LibraryReferences.GetValueOrDefault(library.Name, Array.Empty<string>()))
                    .Select(reference => $"{library.Name} references {reference}"))));
    }

    [Fact]
    public void WebReachesTheDatabaseOnlyThroughPorts()
    {
        AssertNone(Projects.Value["ScoreTracker.Web"].Packages
            .Where(p => p.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) &&
                        p != "Microsoft.EntityFrameworkCore.Design")
            .Select(package => $"ScoreTracker.Web takes {package}"));

        var source = SourceTree.Files().Where(f => f.StartsWith(Web, StringComparison.Ordinal) &&
                                                   Path.GetExtension(f) is ".cs" or ".razor" or ".cshtml").ToArray();
        Assert.True(source.Length > 0, $"no source found under {Web} - the scan read nothing");
        AssertNone(source.Where(f => DatabaseAccess.IsMatch(SourceTree.ReadAllText(f)))
            .Select(f => $"{f} names Entity Framework, which reaches Web through the projects below it"));
    }

    [Fact]
    public void OnlyTheKnownProjectsReferenceApplicationOrWeb()
    {
        AssertNone(Differences("ScoreTracker.Application", ReferencesApplication)
            .Concat(Differences("ScoreTracker.Web", ReferencesWeb)));
    }

    [Fact]
    public void MoqIsTheOnlyMockingLibrary()
    {
        var others = new[] { "AutoFixture", "FakeItEasy", "JustMock", "NSubstitute", "Rhino.Mocks" };
        AssertNone(Projects.Value.Values.SelectMany(project => project.Packages
            .Where(p => others.Any(o => p.StartsWith(o, StringComparison.OrdinalIgnoreCase)))
            .Select(package => $"{project.Name} takes {package}")));
    }

    private static IEnumerable<string> Differences(string target, IReadOnlyList<string> known)
    {
        var actual = Projects.Value.Values.Where(p => p.References.Contains(target)).Select(p => p.Name).ToArray();
        return actual.Except(known).Select(name => $"{name} references {target}")
            .Concat(known.Except(actual).Select(name => $"{name} no longer references {target}: take it off the list"));
    }

    private static Project Read(string path)
    {
        var items = XDocument.Parse(SourceTree.ReadAllText(path)).Descendants()
            .Select(e => (Kind: e.Name.LocalName, Include: e.Attribute("Include")?.Value))
            .Where(i => i.Include != null).ToArray();
        return new Project(Path.GetFileNameWithoutExtension(path),
            items.Where(i => i.Kind is "PackageReference" or "FrameworkReference").Select(i => i.Include!).ToArray(),
            items.Where(i => i.Kind == "ProjectReference")
                .Select(i => Path.GetFileNameWithoutExtension(i.Include!.Replace('\\', '/'))).ToArray());
    }

    private static void AssertNone(IEnumerable<string> found)
    {
        var problems = found.OrderBy(p => p, StringComparer.Ordinal).ToArray();
        Assert.True(problems.Length == 0,
            $"A new package or project reference is a question for the owner:\n{string.Join("\n", problems)}");
    }

    private sealed record Project(string Name, IReadOnlyList<string> Packages, IReadOnlyList<string> References);
}
