using System.Reflection;
using MediatR;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ScoreTracker.Identity.Contracts.Queries;

namespace ScoreTracker.Web.Services;

public sealed class SiteHealth(IMediator mediator) : IHealthCheck
{
    public const string Address = "/health";

    private static readonly TimeSpan LongestAnswer = TimeSpan.FromSeconds(5);

    private static readonly string Commit = typeof(SiteHealth).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+').ElementAtOrDefault(1) ?? "";

    public static HealthCheckOptions Answer { get; } = new()
    {
        ResponseWriter = (context, report) => context.Response.WriteAsJsonAsync(new { status = report.Status.ToString(), commit = Commit })
    };

    public static void AddTo(IServiceCollection services)
    {
        services.AddHealthChecks().AddCheck<SiteHealth>("database", null, [], LongestAnswer);
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await mediator.Send(new GetUserByIdQuery(Guid.Empty), cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
