using System.Text;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.ToolCode;
using Swashbuckle.AspNetCore.Swagger;

namespace ScoreTracker.Web.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
public sealed class ToolGuideController(IMediator mediator, ICurrentUserAccessor currentUser, FeatureGate features,
    IDateTimeOffsetAccessor clock, IAsyncSwaggerProvider schema) : Controller
{
    [HttpGet("/Developers/{toolId:guid}/guide")]
    public async Task<IActionResult> Guide(Guid toolId, [FromQuery(Name = "in")] string? language, CancellationToken cancellationToken)
    {
        if (!currentUser.IsLoggedIn || !features.IsOn(FeatureToggle.CommunityToolsPages)) return NotFound();
        if (await mediator.Send(new GetToolQuery(toolId), cancellationToken) is not { } tool) return NotFound();

        var keys = await mediator.Send(new GetToolApiKeysQuery(toolId), cancellationToken);
        var about = AboutTheTool.Of(tool, keys, $"{Request.Scheme}://{Request.Host}", clock.Now);
        var endpoints = new GuideEndpoints(await schema.GetSwaggerAsync("v1")).InWords();
        return File(Encoding.UTF8.GetBytes(ToolGuide.For(about, SampleLanguages.Of(language), endpoints)),
            "text/markdown; charset=utf-8", ToolGuide.FileNameFor(tool.Name));
    }
}
