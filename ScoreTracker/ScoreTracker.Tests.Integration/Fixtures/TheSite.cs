using System.Diagnostics;
using System.Text.Json;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using ScoreTracker.Application.Handlers;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts;
using ScoreTracker.Operations.Domain;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Tests.Integration.Fixtures;

[ExcludeFromCodeCoverage]
internal sealed class TheSite : IAsyncDisposable
{
    private static readonly StatementLog Heard = new();

    private static readonly Type[] OffTheMachine =
    [
        typeof(IBotClient), typeof(IPiuGameApi), typeof(IPiuCenterClient), typeof(IAdminNotificationClient), typeof(IFileUploadClient), typeof(IStepFileStore),
        typeof(IWebhookDeliveryClient), typeof(ILanguageModelBatchClient), typeof(ILanguageModelClient), typeof(IShareCardRenderer), typeof(IDevEnvironmentSeeder), typeof(ITelemetryClient), typeof(IOfficialChannelClient), typeof(IGitHubClient)
    ];

    private readonly ServiceProvider _services;
    private IBusControl? _running;

    static TheSite()
    {
        ActivitySource.AddActivityListener(new ActivityListener
        {
            ShouldListenTo = source => source.Name == "MassTransit",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        });
    }

    public TheSite(SqlServerFixture fixture, params IInterceptor[] watching) : this(fixture, _ => { }, watching)
    {
    }

    private TheSite(SqlServerFixture fixture, Action<IServiceCollection> also, params IInterceptor[] watching)
    {
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(() => Now);
        var words = new Mock<ILocalizedTextAccessor>();
        words.Setup(w => w.Get(It.IsAny<string?>(), It.IsAny<string>())).Returns((string? _, string key) => key);
        words.Setup(w => w.Get(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<object[]>())).Returns((string? _, string key, object[] args) => string.Format(key, args));

        var services = new ServiceCollection().AddLogging().AddMemoryCache();
        services.Configure<JsonSerializerOptions>(json =>
        {
            json.Converters.Add(Name.Converter);
            json.Converters.Add(PhoenixScore.Converter);
        });
        services.AddMediatR(o => o.RegisterServicesFromAssemblies([typeof(GetSavedChartsHandler).Assembly, .. VerticalAssemblies.All()]));
        services.AddInfrastructure(new AzureBlobConfiguration(), new SqlConfiguration { ConnectionString = fixture.ConnectionString }, new SendGridConfiguration());
        services.ConfigureDbContext<ChartAttemptDbContext>(o => o.AddInterceptors(watching));
        services.AddTransient<IUserAccessService, UserAccessService>().AddTransient<IBulkChartJsonParser, BulkChartJsonParser>().AddTransient<IScoreProjector, ScoreProjector>();
        services.AddScoped<ICurrentUserAccessor, WhoeverAsks>().AddSingleton(clock.Object).AddSingleton(words.Object);
        services.AddSingleton(Mock.Of<IRandomNumberGenerator>()).AddSingleton(Mock.Of<IAccountProofReader>()).AddSingleton(Bus.Object).AddSingleton(Mock.Of<IMessageScheduler>());
        foreach (var port in OffTheMachine) services.RemoveAll(port).AddSingleton(port, ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(port))!).Object);
        also(services);
        _services = services.BuildServiceProvider();
    }

    public DateTimeOffset Now { get; set; } = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    public User? Player { get; set; }

    public Mock<IBus> Bus { get; } = new();

    public static async Task<TheSite> WithItsBus(SqlServerFixture fixture)
    {
        var site = new TheSite(fixture, services => services.RemoveAll<IBus>().RemoveAll<IMessageScheduler>().AddMassTransit(bus =>
        {
            VerticalConsumers.AddAll(bus);
            bus.AddDelayedMessageScheduler();
            bus.UsingInMemory((context, line) =>
            {
                line.ConfigureEndpoints(context);
                line.UseDelayedMessageScheduler();
            });
        }));
        await (site._running = site.Get<IBusControl>()).StartAsync();
        return site;
    }

    public T Get<T>() where T : class => ActivatorUtilities.GetServiceOrCreateInstance<T>(_services);

    public Task<T> Send<T>(IRequest<T> request) => Visit(mediator => mediator.Send(request));

    public Task Send(IRequest request) => Visit(async mediator =>
    {
        await mediator.Send(request);
        return true;
    });

    public Task<IReadOnlyList<string>> Statements(Func<Task> act) => Heard.During(act);

    private async Task<T> Visit<T>(Func<IMediator, Task<T>> ask)
    {
        await using var visit = _services.CreateAsyncScope();
        if (Player != null) visit.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(Player);
        return await ask(visit.ServiceProvider.GetRequiredService<IMediator>());
    }

    public async ValueTask DisposeAsync()
    {
        if (_running != null) await _running.StopAsync();
        await _services.DisposeAsync();
    }

    private sealed class WhoeverAsks : ICurrentUserAccessor
    {
        private User? _user;

        public bool IsLoggedIn => _user != null;

        public User User => _user ?? throw new UserNotLoggedInException();

        public bool IsLoggedInAsAdmin => _user is { IsAdmin: true };

        public void SetScopedUser(User user) => _user = user;

        public Task SetCurrentUser(User user)
        {
            _user = user;
            return Task.CompletedTask;
        }
    }
}
