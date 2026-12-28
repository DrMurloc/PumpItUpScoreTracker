using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.SessionsPage;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Middleware;

public sealed class ImportScoresAddressMiddleware(RequestDelegate next)
{
    public const string Address = "/UploadPhoenixScores";

    public async Task InvokeAsync(HttpContext context, ICurrentUserAccessor currentUser, FeatureGate features,
        ShellModelFactory shell)
    {
        if (currentUser.IsLoggedIn && features.IsOn(FeatureToggle.Skyline)
                                   && (await shell.BuildAsync(context, context.RequestAborted)).CurrentMix.HasOfficialSite())
        {
            context.Response.Redirect(SessionsAddress.WithTheOptionsOpen(currentUser.User.Id));
            return;
        }

        await next(context);
    }
}
