using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using MudBlazor;
using MudBlazor.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Theming;

namespace ScoreTracker.Tests.E2E.Storybook;

internal static class MudBlazorBeside
{
    private const string Stylesheet = """<link rel="stylesheet" data-beside href="/_content/MudBlazor/MudBlazor.min.css">""";
    private const string BodyOfTheSite = """
                                         <style>body {
                                           font: var(--mud-typography-default-weight) var(--mud-typography-default-size)/var(--mud-typography-default-lineheight) var(--mud-typography-default-family) !important;
                                           letter-spacing: var(--mud-typography-default-letterspacing) !important;
                                         }</style>
                                         """;

    public static async Task<string> StylesAsync()
    {
        await using var services = new ServiceCollection().AddLogging().AddMudServices().AddSingleton<IJSRuntime, NoScript>().BuildServiceProvider();
        await using var html = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var theme = ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(MudThemeProvider.Theme)] = MixThemes.ThemeFor(MixEnum.Phoenix2) });
        return Stylesheet + await html.Dispatcher.InvokeAsync(async () => (await html.RenderComponentAsync<MudThemeProvider>(theme)).ToHtmlString()) + BodyOfTheSite;
    }

    private sealed class NoScript : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }
}
