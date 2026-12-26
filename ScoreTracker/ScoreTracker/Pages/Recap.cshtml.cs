using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Recaps;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Pages;

public sealed class RecapModel(IMediator mediator, FeatureGate features) : PageModel
{
    public OpenedRecap Recap { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid userId, string edition, CancellationToken cancellationToken)
    {
        var asked = RecapEditions.All.FirstOrDefault(e => e.Key == edition);
        if (asked == null || !features.IsOn(asked.Toggle)) return NotFound();

        var seen = await mediator.Send(new GetRecapQuery(asked.Key, userId), cancellationToken);
        if (seen == null) return LocalRedirect("/");

        var charts = new List<Chart>();
        foreach (var mix in seen.MixesOfItsCharts())
            charts.AddRange(await mediator.Send(new GetChartsQuery(mix), cancellationToken));

        Recap = new OpenedRecap(asked, seen, charts);
        Response.Headers.CacheControl = "no-store";
        return Page();
    }
}
