using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScoreTracker.Web;
using ScoreTracker.Web.Accessors;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class LanguageCatalogueTests
{
    private static readonly ResourceManagerStringLocalizerFactory Catalogues = new(
        Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance);

    [Fact]
    [Trait("Verifies", "HOME-008")]
    [Trait("Verifies", "COMPWID-001")]
    [Trait("Verifies", "PROGWID-001")]
    public void EveryTextOfTheAddWidgetsPanelHasAnEntry()
    {
        var english = Catalogues.Create(typeof(App));
        var texts = WidgetRegistry.All.SelectMany(widget => (widget.DrawerPresets is { } presets
                ? presets.SelectMany(preset => new[] { preset.NameKey, preset.DescriptionKey })
                : new[] { widget.NameKey, widget.DescriptionKey })
            .Append(widget.Category.ToString()));

        Assert.Empty(texts.Distinct().Where(text => english[text].ResourceNotFound));
    }

    [Theory]
    [InlineData("es-ES")]
    [InlineData("es-MX")]
    [InlineData("fr-FR")]
    [InlineData("it-IT")]
    [InlineData("ja-JP")]
    [InlineData("ko-KR")]
    [InlineData("pt-BR")]
    public void TheToDoListIsCalledWhatItsTitleCallsIt(string culture)
    {
        var texts = new ResxLocalizedTextAccessor(Catalogues);
        var title = texts.Get(culture, "To Do");

        Assert.All(new[]
        {
            "Add to ToDo", "Add to ToDo List", "Added to ToDo List!", "On ToDo List", "Remove from ToDo",
            "Remove from ToDo List", "Removed from ToDo List!", "Charts from your To Do list.", "Unpassed ToDos"
        }, key => Assert.Contains(title, texts.Get(culture, key), StringComparison.OrdinalIgnoreCase));
    }
}
