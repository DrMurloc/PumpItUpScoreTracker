using Bunit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.Pql;

namespace ScoreTracker.Tests.Components.Pql;

public abstract class PqlTestBase : ComponentTestBase
{
    protected static readonly Guid PlayerOne = Guid.NewGuid();

    protected PqlTestBase()
    {
        this.RenderInteractive();
        Mediator.Setup(m => m.Send(It.IsAny<GetPqlHelpQuery>(), It.IsAny<CancellationToken>()))
            .Returns((IRequest<PqlHelp> asked, CancellationToken _) =>
            {
                Asked.Add((GetPqlHelpQuery)asked);
                return Task.FromResult(Answer((GetPqlHelpQuery)asked));
            });
    }

    protected IStringLocalizer<App> L => Services.GetRequiredService<IStringLocalizer<App>>();

    protected List<GetPqlHelpQuery> Asked { get; } = [];

    protected Func<GetPqlHelpQuery, PqlHelp> Answer { get; set; } = asked => About(asked.Text);

    protected static PqlHelp About(string text)
    {
        return new PqlHelp(text, PqlPieces.Of(text)) { Whole = text, IsWhole = true, Count = 144, AllFields = 27 };
    }

    protected IRenderedComponent<PqlField> Field(string value = "", MixEnum mix = MixEnum.Phoenix2,
        Action<ComponentParameterCollectionBuilder<PqlField>>? with = null, bool isSignedIn = true)
    {
        return RenderComponent<PqlField>(field =>
        {
            field.Add(f => f.Mixes, [mix]).Add(f => f.UserId, isSignedIn ? PlayerOne : null).Add(f => f.Label, "Which charts")
                .Add(f => f.Value, value);
            with?.Invoke(field);
        });
    }

    protected IRenderedComponent<PqlField> Showing(Func<PqlHelp, PqlHelp> help, MixEnum mix = MixEnum.Phoenix2)
    {
        Answer = asked => help(About(asked.Text));
        return Field("level = S20", mix);
    }

    protected static Task AskAsync(IRenderedFragment field, FilterAskedEventArgs asked)
    {
        return field.Find(".piu-filterfield").TriggerEventAsync("onfilterasked", asked);
    }

    protected static string Read(IRenderedFragment page, string selector)
    {
        return string.Join(' ', page.Find(selector).TextContent.Split((char[]?)null,
            StringSplitOptions.RemoveEmptyEntries));
    }
}
