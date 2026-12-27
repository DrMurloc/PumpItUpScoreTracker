using System.Globalization;
using Microsoft.AspNetCore.Http;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Theming;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

internal static class SiteAround
{
    private const string ConnectsAsItDoes = """
        <div id="components-reconnect-modal"></div>
        <script src="_framework/blazor.web.js" autostart="false"></script>
        <script>Blazor.start({ circuit: { reconnectionOptions: { maxRetries: 200, retryIntervalMilliseconds: 150 } } });</script>
        <script src="js/credential-storage.js"></script>
        """;

    public static string Head(MixEnum mix, string title)
    {
        return $"""
            <!DOCTYPE html>
            <html lang="{CultureInfo.CurrentUICulture.TwoLetterISOLanguageName}"><head><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><base href="/" />
            <title>{title}</title>
            <link href="https://fonts.googleapis.com/css?family=Roboto:300,400,500,700&display=swap" rel="stylesheet" />
            {string.Concat(new[] { "_content/MudBlazor/MudBlazor.min.css", "css/site.css" }.Select(Stylesheet))}
            <style>{Palettes.LibraryVariables}</style>
            {string.Concat(LibraryFiles.Styles.Select(file => LibraryFiles.Folder + file).Append("css/shell-panel.css").Select(Stylesheet))}
            <style>{MixThemes.CssVariablesFor(mix)}</style>
            {MudBlazorBeside.BodyOfTheSite}
            </head><body class="{MixThemes.CssClassFor(mix)}">
            """;
    }

    public static string Foot(HttpContext http, string beforeItConnects = "")
    {
        return $"""
            {string.Concat(new[] { "site-search", "shell-recents", "shell-tally", "shell-panel" }.Select(name => Script($"js/{name}.js")))}
            {string.Concat(LibraryFiles.Scripts.Select(file => Script(LibraryFiles.Folder + file)))}
            {beforeItConnects}
            {(http.Request.Query.ContainsKey("connects") ? ConnectsAsItDoes : "")}
            {Script("js/page-dock.js")}
            {Script("js/challenge-board.js")}
            </body></html>
            """;
    }

    private static string Script(string file)
    {
        return $"<script src=\"{file}\"></script>";
    }

    private static string Stylesheet(string file)
    {
        return $"<link rel=\"stylesheet\" href=\"{file}\" />";
    }
}
