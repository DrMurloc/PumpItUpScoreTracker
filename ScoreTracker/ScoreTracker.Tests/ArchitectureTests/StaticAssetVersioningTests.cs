using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Cache-busting ratchet (2026-07-26): every stylesheet and script the app ships is
///     requested by its content-hashed name, so a release that changes a file changes its URL
///     and a browser holding the previous copy cannot paint last release's styles over this
///     release's markup. The mechanism is MapStaticAssets: markup reads
///     @Assets["css/site.css"] and gets css/site.&lt;hash&gt;.css back. Nothing hand-versioned,
///     nothing raw. Rules here are added, never removed.
/// </summary>
public sealed class StaticAssetVersioningTests
{
    private static readonly Regex AssetTag =
        new("""<(?:link|script)\b[^>]*?(?:href|src)\s*=\s*"(?<url>[^"@][^"]*\.(?:css|js)(?:\?[^"]*)?)"[^>]*>""",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly string[] FrameworkOwned = { "_framework/blazor.web.js" };

    [Fact]
    [Trait("Verifies", "PAGE-015")]
    public void ShippedStylesheetsAndScriptsAreContentHashed()
    {
        var violations = new List<string>();

        foreach (var file in UiSource.FilesAnywhere(".razor", ".cshtml"))
        {
            var isRazorPage = file.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase);
            foreach (Match match in AssetTag.Matches(SourceTree.ReadAllText(file)))
            {
                var url = match.Groups["url"].Value;
                if (IsExternal(url) || FrameworkOwned.Any(f =>
                        url.EndsWith(f, StringComparison.OrdinalIgnoreCase)))
                    continue;
                if (isRazorPage && match.Value.Contains("asp-append-version=\"true\"", StringComparison.Ordinal))
                    continue;
                violations.Add(isRazorPage
                    ? $"""{file}: "{url}" is served under its plain name with no version — add asp-append-version="true" so the URL changes when the file does."""
                    : $"""{file}: "{url}" is served under its plain name — a browser holding the previous release's copy has no way to know it changed. Use @Assets["{url.TrimStart('/').Split('?')[0]}"] instead.""");
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    ///     @Assets only hands back hashed names because MapStaticAssets published them. Swap it
    ///     back for UseStaticFiles and every @Assets lookup silently returns the plain path
    ///     again — the markup still compiles, the pages still render, and the caching is gone
    ///     with nothing to notice it. This is that notice.
    /// </summary>
    [Fact]
    [Trait("Verifies", "PAGE-015")]
    public void StaticAssetsAreServedFromTheBuildManifest()
    {
        var program = SourceTree.ReadAllText(UiSource.Host + "Program.cs");

        Assert.True(program.Contains("app.MapStaticAssets()", StringComparison.Ordinal),
            "Program.cs no longer calls app.MapStaticAssets() — @Assets[...] lookups across the app fall back to unhashed paths and every release goes back to serving stale CSS.");
        Assert.False(program.Contains("app.UseStaticFiles()", StringComparison.Ordinal),
            "Program.cs calls app.UseStaticFiles() again. It short-circuits ahead of routing, so it answers /css/site.css before the manifest endpoint can, without the ETag revalidation MapStaticAssets attaches.");
    }

    /// <summary>
    ///     Three scripts are ES modules the circuit imports by name at runtime
    ///     (JSRuntime "import" of ./js/helpers.js and friends), where there is no tag to hang
    ///     @Assets on. The import map is what rewrites those specifiers to the hashed names in
    ///     the browser; without it those three quietly become the only stale-able assets left.
    /// </summary>
    [Fact]
    [Trait("Verifies", "PAGE-015")]
    public void ModuleImportsResolveThroughAnImportMap()
    {
        var app = SourceTree.ReadAllText(UiSource.Host + "App.razor");

        Assert.True(app.Contains("<ImportMap", StringComparison.Ordinal),
            "App.razor has no <ImportMap /> — the JS modules loaded through JSRuntime \"import\" would resolve to their unhashed names and cache across releases.");
    }

    private static bool IsExternal(string url)
    {
        return url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
               || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
               || url.StartsWith("//", StringComparison.Ordinal);
    }
}
