using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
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

        Recap = await OpenedRecap.With(mediator, asked, seen, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Page();
    }
}
