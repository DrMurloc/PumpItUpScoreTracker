using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Queries;

namespace ScoreTracker.Web.Services.Localization;

public sealed class UserSettingRequestCultureProvider : RequestCultureProvider
{
    public const string SettingKey = "Culture";

    public override async Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        var userId = SignedInUserId(httpContext);
        if (userId == null) return null;

        var settings = await Settings(httpContext, userId.Value);
        var saved = settings.TryGetValue(SettingKey, out var stored)
            ? SupportedCultures.ResolveClosest(stored)
            : null;

        return saved == null ? null : new ProviderCultureResult(saved);
    }

    private static Guid? SignedInUserId(HttpContext httpContext)
    {
        if (httpContext.User.Identity?.IsAuthenticated != true) return null;

        return Guid.TryParse(httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id)
            ? id
            : null;
    }

    private static async Task<IDictionary<string, string>> Settings(HttpContext httpContext, Guid userId)
    {
        try
        {
            var cache = httpContext.RequestServices.GetRequiredService<IMemoryCache>();
            return (await cache.GetOrCreateAsync(ShellModelFactory.SettingsCacheKey(userId), entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = ShellModelFactory.SettingsTtl;
                return httpContext.RequestServices.GetRequiredService<IMediator>()
                    .Send(new GetUserUiSettingsQuery(userId), httpContext.RequestAborted);
            }))!;
        }
        catch (Exception e) when (!httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.RequestServices.GetRequiredService<ILogger<UserSettingRequestCultureProvider>>()
                .LogWarning(e, "Could not read the saved language for {UserId}", userId);
            return new Dictionary<string, string>();
        }
    }
}
