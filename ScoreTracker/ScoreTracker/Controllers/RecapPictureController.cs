using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using ScoreTracker.Application.Queries;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps;
using ScoreTracker.Web.Components.Recaps.Year2026.Cards;
using ScoreTracker.Web.Security;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
public sealed class RecapPictureController(IMediator mediator, FeatureGate features, IStringLocalizer<App> texts, DifficultyGlow glow) : Controller
{
    [HttpGet("/Player/{userId:guid}/Recap/{edition}/Card.png")]
    [EnableRateLimiting(SearchLimit.PolicyName)]
    public async Task<IActionResult> Card(Guid userId, string edition, CancellationToken cancellationToken)
    {
        var asked = RecapEditions.All.FirstOrDefault(e => e.Key == edition);
        if (asked == null || !features.IsOn(asked.Toggle)) return NotFound();

        var seen = await mediator.Send(new GetRecapQuery(asked.Key, userId), cancellationToken);
        if (seen?.Deck?.Card == null) return NotFound();

        var recap = await OpenedRecap.With(mediator, asked, seen.ForAStranger(), cancellationToken);
        if (CardInAPicture.Of(recap, texts, await glow.EndsShownOn(MixEnum.Phoenix2, cancellationToken)) is not { } card) return NotFound();

        Response.Headers.CacheControl = "no-store";
        return File(await mediator.Send(new GetRecapShareCardQuery(card), cancellationToken), "image/png");
    }
}
