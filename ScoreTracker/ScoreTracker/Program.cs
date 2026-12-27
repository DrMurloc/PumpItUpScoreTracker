using BlazorApplicationInsights;
using Hangfire;
using Hangfire.SqlServer;
using MassTransit;
using MediatR;
using MediatR.Pipeline;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.OpenApi;
using MudBlazor.Services;
using ScoreTracker.Application.Handlers;
using ScoreTracker.Catalog.Wiring;
using ScoreTracker.ChartComments.Wiring;
using ScoreTracker.ChartIntelligence.Wiring;
using ScoreTracker.Communities.Wiring;
using ScoreTracker.CommunityTools.Wiring;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.EventCompetition.Wiring;
using ScoreTracker.HomePage.Wiring;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Wiring;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.PlayerProgress.Wiring;
using ScoreTracker.Randomizer.Wiring;
using ScoreTracker.Rivals.Wiring;
using ScoreTracker.Seasons.Wiring;
using ScoreTracker.ScoreLedger.Wiring;
using ScoreTracker.Translations.Wiring;
using ScoreTracker.WeeklyChallenge.Wiring;
using ScoreTracker.Web;
using ScoreTracker.Web.Accessors;
using ScoreTracker.Data.DevTooling;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.HostedServices;
using ScoreTracker.Web.Middleware;
using ScoreTracker.Web.Security;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using ScoreTracker.Web.Services.Localization;
using ScoreTracker.Web.Services.Search;
using ScoreTracker.Web.Services.UiNotifications;
using ScoreTracker.Web.Shared;
using ScoreTracker.Web.Swagger;
using Swashbuckle.AspNetCore.Filters;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.Configure<JsonSerializerOptions>(o =>
{
    o.Converters.Add(Name.Converter);
    o.Converters.Add(PhoenixScore.Converter);
});

builder.Services.AddRazorPages(options => options.Conventions.AddPageRoute("/FrontDoor", "Login"));
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromHours(1);
    });
var discordConfig = builder.Configuration.GetSection("Discord").Get<DiscordConfiguration>();
var googleConfig = builder.Configuration.GetSection("Google").Get<GoogleConfiguration>();
var facebookConfig = builder.Configuration.GetSection("Facebook").Get<FacebookConfiguration>();

builder.Services.AddCors(o =>
{
    o.AddPolicy("API", p =>
    {
        p.AllowAnyOrigin();
        p.AllowAnyHeader();
        p.AllowAnyMethod();
    });
});
builder.Services.Configure<DiscordConfiguration>(builder.Configuration.GetSection("Discord"));
builder.Services.Configure<DevAuthConfiguration>(builder.Configuration.GetSection("DevAuth"));
builder.Services.Configure<ScoreTracker.Data.Configuration.ClaudeApiConfiguration>(
    builder.Configuration.GetSection("ClaudeApi"));
builder.Services.Configure<ProdSyncConfiguration>(builder.Configuration.GetSection("ProdSync"));
builder.Services.Configure<ScoreTracker.CommunityTools.Wiring.CommunityToolsConfiguration>(
    builder.Configuration.GetSection(
        ScoreTracker.CommunityTools.Wiring.CommunityToolsConfiguration.SectionName));
builder.Services.Configure<PiuGameConfiguration>(builder.Configuration.GetSection("PiuGame"));
builder.Services.Configure<ScoreTracker.Translations.Wiring.TranslationsConfiguration>(
    builder.Configuration.GetSection("Translations"));
builder.Services.Configure<PiuCenterConfiguration>(builder.Configuration.GetSection("PiuCenter"));
builder.Services.Configure<GoogleConfiguration>(builder.Configuration.GetSection("Google"));
var sqlConfig = builder.Configuration.GetSection("SQL").Get<SqlConfiguration>()!;
builder.Services.AddMassTransit(o =>
{
    o.AddConsumers(typeof(RecurringJobRunner).Assembly);
    VerticalConsumers.AddAll(o);

    o.AddDelayedMessageScheduler();

    o.UsingInMemory((context, cfg) =>
    {
        cfg.ConfigureEndpoints(context);

        cfg.UseDelayedMessageScheduler();
    });
});
builder.Services.AddHangfire(cfg => cfg
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(sqlConfig.ConnectionString, new SqlServerStorageOptions
    {
        SchemaName = "HangFire",
        PrepareSchemaIfNecessary = true,
        QueuePollInterval = TimeSpan.FromSeconds(15)
    }));
builder.Services.AddHangfireServer();
builder.Services.AddTransient<RecurringJobRunner>();
var signIn = builder.Services.AddAuthentication("DefaultAuthentication")
    .AddCookie("DefaultAuthentication", o =>
    {
        o.SlidingExpiration = true;
        o.ExpireTimeSpan = TimeSpan.FromDays(30);
        o.Cookie.MaxAge = o.ExpireTimeSpan;
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var userIdClaim = ctx.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId)) return;

            var issuedAtClaim = ctx.Principal?.FindFirst(ScoreTrackerClaimTypes.ClaimsIssuedAt)?.Value;
            var issuedAt = DateTimeOffset.TryParse(issuedAtClaim, out var parsed)
                ? parsed
                : DateTimeOffset.MinValue;

            var users = ctx.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
            var invalidatedAt = await users.GetClaimsInvalidatedAt(userId, ctx.HttpContext.RequestAborted);
            if (issuedAt < invalidatedAt)
            {
                ctx.HttpContext.Features.Set(new EndedSignIn(ctx.Principal!));
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync("DefaultAuthentication");
            }
        };
    })
    .AddCookie("ExternalAuthentication", o =>
    {
        o.SlidingExpiration = false;
        o.ExpireTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddScheme<AuthenticationSchemeOptions, ApiTokenAuthenticationScheme>("ApiToken", o => { })
    .AddScheme<AuthenticationSchemeOptions, ToolKeyAuthenticationScheme>(
        ToolKeyAuthenticationScheme.SchemeName, o => { });

if (!string.IsNullOrWhiteSpace(discordConfig?.ClientId))
    signIn.AddDiscord("Discord", o =>
    {
        o.ClientId = discordConfig.ClientId;
        o.ClientSecret = discordConfig.ClientSecret;
        o.SignInScheme = "ExternalAuthentication";
    });
if (!string.IsNullOrWhiteSpace(googleConfig?.ClientId))
    signIn.AddGoogle("Google", o =>
    {
        o.ClientId = googleConfig.ClientId;
        o.ClientSecret = googleConfig.ClientSecret;
        o.SignInScheme = "ExternalAuthentication";
    });
if (!string.IsNullOrWhiteSpace(facebookConfig?.AppId))
    signIn.AddFacebook("Facebook", o =>
    {
        o.AppId = facebookConfig.AppId;
        o.AppSecret = facebookConfig.AppSecret;
        o.SignInScheme = "ExternalAuthentication";
    });

builder.Services.AddRateLimiter(o => o.AddApiV2Policy().AddPolicy<string, SearchLimit>(SearchLimit.PolicyName));
builder.Services.AddSwaggerExamplesFromAssemblyOf<RecordPhoenixScoreDtoExample>();
builder.Services.AddSwaggerGen(o =>
{
    o.ExampleFilters();
    o.UseInlineDefinitionsForEnums();
    var xml = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var path = Path.Combine(AppContext.BaseDirectory, xml);
    o.IncludeXmlComments(path);
    const string schemeId = "basic";
    const string toolSchemeId = "toolKey";

    o.AddSecurityDefinition(schemeId, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        In = ParameterLocation.Header,
        Scheme = "basic",
        Description = "Personal API token from your Account page. Put anything in for username. " +
                      "A tool API key also works here."
    });

    o.AddSecurityDefinition(toolSchemeId, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        In = ParameterLocation.Header,
        Scheme = "bearer",
        Description = "Tool API key from /Developers, e.g. piu_scores_live_… — paste the key itself, " +
                      "without the word Bearer. Authenticates the tool across the players who " +
                      "granted it access."
    });

    o.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(schemeId, document)] = new List<string>(),
        [new OpenApiSecuritySchemeReference(toolSchemeId, document)] = new List<string>()
    });
    o.SchemaFilter<EnumSchemaFilter>();
});

builder.Services.AddAuthorization(o =>
    {
        o.AddPolicy(nameof(ApiTokenAttribute), p => p.RequireAssertion(ApiTokenAttribute.AuthPolicy));
        o.AddPolicy(nameof(ApiV2Attribute), p => p.RequireAssertion(ApiV2Attribute.AuthPolicy));
    });
builder.Services.AddBlazorApplicationInsights()
    .AddTransient<IPhoenixScoreFileExtractor, PhoenixScoreFileExtractor>()
    .AddMudServices()
    .AddScoped<ICurrentUserAccessor, HttpContextUserAccessor>()
    .AddScoped<AmbientUserContext>()
    .AddSingleton<IUiNotificationHub, UiNotificationHub>()
    .AddTransient<IUiSettingsAccessor, UiSettingsAccessor>()
    .AddSingleton<AccountProofService>()
    .AddSingleton<IAccountProofReader>(services => services.GetRequiredService<AccountProofService>())
    .AddSingleton<LeftForThePlayer>()
    .AddHttpContextAccessor()
    .AddHttpClient()
    .AddHostedService<BotHostedService>()
    .AddHostedService<ChartPageCacheWarmer>()
    .AddHostedService<PeerScoreCacheWarmer>()
    .AddHostedService<StartupRecoveryPublisher>()
    .AddMediatR(o =>
    {
        o.AddRequestPostProcessor<IRequestPostProcessor<SaveUserUiSettingCommand, Unit>,
            UiSettingCacheEviction>();
        o.AddRequestPostProcessor<IRequestPostProcessor<ClearUserUiSettingCommand, Unit>,
            UiSettingCacheEviction>();
        o.RegisterServicesFromAssemblies(
            new[] { typeof(GetSavedChartsHandler).Assembly, typeof(MainLayout).Assembly }
                .Concat(VerticalAssemblies.All()).ToArray());
    })
    .AddTransient<IUserAccessService, UserAccessService>()
    .AddTransient<IBulkChartJsonParser, BulkChartJsonParser>()
    .AddTransient<IScoreProjector, ScoreProjector>()
    .AddInfrastructure(builder.Configuration.GetSection("AzureBlob").Get<AzureBlobConfiguration>(),
        sqlConfig,
        builder.Configuration.GetSection("Sendgrid").Get<SendGridConfiguration>())
    .AddTransient<IDateTimeOffsetAccessor, DateTimeOffsetAccessor>()
    .AddTransient<IRandomNumberGenerator, RandomNumberGenerator>()
    .AddTransient<ILocalizedTextAccessor, ResxLocalizedTextAccessor>()
    .AddControllers();
builder.Services.Configure<KeyVaultConfiguration>(builder.Configuration.GetSection("KeyVault"));
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddScoped<IStringLocalizer<App>, StringLocalizer<App>>();
builder.Services.AddScoped<IStringLocalizer>(services => services.GetRequiredService<IStringLocalizer<App>>());
builder.Services.AddScoped<ScoreTracker.Components.Toasts>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ChartScoringLevels>();
builder.Services.AddScoped<DifficultyGlow>();
builder.Services.AddScoped<FeatureGate>();
builder.Services.AddScoped<StorybookAddress>();
builder.Services.AddScoped<PageDockService>();
builder.Services.AddScoped<ShellContext>();
builder.Services.AddScoped<ShellModelFactory>();
builder.Services.AddScoped<ScoreTracker.Web.Services.Navigation.PanelModelFactory>();
builder.Services.AddScoped<SearchFiles>();
builder.Services.AddScoped<SearchPeople>();
builder.Services.AddScoped<ScoreTracker.Web.Services.SessionBreakdownBuilder>();
builder.Services.AddScoped<ChartUrlResolver>();
builder.Services.AddScoped<PlainTierLists>();
builder.Services.AddScoped<StaticHeadResolver>();
builder.Services.AddScoped<IImportCredentialClientStore, ImportCredentialClientStore>();
builder.Services.AddScoped<BrokenScorePreference>();
builder.Services.AddTransient<ScoreImport>();
builder.Services.AddScoped<ScoreTracker.Web.Services.HomeDashboard.ChartCatalogCache>();
builder.Services.AddScoped<ScoreTracker.Web.Services.HomeDashboard.ByLevelDataSource>();
builder.Services.AddScoped<ScoreTracker.Web.Services.HomeDashboard.CommunityGlowReader>();
builder.Services.AddScoped<ScoreTracker.Web.Services.Theming.ScoreColorPreferences>();
builder.Services.AddCookiePolicy(opts =>
{
    opts.CheckConsentNeeded = ctx => false;
    opts.OnAppendCookie = ctx => { ctx.CookieOptions.Expires = DateTimeOffset.UtcNow.AddDays(30); };
});

var app = builder.Build();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    await next();
});

await app.Services.ApplyOrReportMigrationsAsync(builder.Configuration["AutoMigrate"] == "true");


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    if (context.Request.Path.Equals("/StepArtists", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/Charts", true);
        return;
    }

    await next();
});

app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    var isLegacyAlias = path.Equals("/ChartSkills", StringComparison.OrdinalIgnoreCase) ||
                        path.Equals("/PersonalizedTierList", StringComparison.OrdinalIgnoreCase) ||
                        path.Equals("/TierLists/Old", StringComparison.OrdinalIgnoreCase);
    var isLegacyQueryForm = path.Equals("/TierLists", StringComparison.OrdinalIgnoreCase) &&
                            (context.Request.Query.ContainsKey("Difficulty") ||
                             context.Request.Query.ContainsKey("ChartType"));
    if (isLegacyAlias || isLegacyQueryForm)
    {
        var query = context.Request.Query;
        var type = Enum.TryParse<ScoreTracker.SharedKernel.Enums.ChartType>(query["ChartType"], true,
            out var parsedType)
            ? parsedType
            : ScoreTracker.SharedKernel.Enums.ChartType.Double;
        var level = int.TryParse(query["Difficulty"], out var parsedLevel) && parsedLevel is >= 1 and <= 29
            ? parsedLevel
            : 18;
        var target = $"/TierLists/{type}/{level}";
        if (query.TryGetValue("TierListType", out var lens) && !string.IsNullOrWhiteSpace(lens))
            target += $"?TierListType={Uri.EscapeDataString(lens.ToString())}";
        context.Response.Redirect(target, true);
        return;
    }

    await next();
});

app.UseSwagger();
app.UseSwaggerUI(c => { });
app.UseWhen(context => context.Request.Path.StartsWithSegments("/Player") || context.Request.Path.StartsWithSegments("/Recap"),
    player => player.UseMiddleware<NotFoundPageMiddleware>());
app.UseRouting();

app.UseCors();
app.UseAuthentication();

app.UseRequestLocalization(CultureResolution.BuildOptions());

app.UseRateLimiter();
app.UseMiddleware<ApiRequestLogMiddleware>();
app.UseAuthorization();
app.UseAntiforgery();

app.Use(async (context, next) =>
{
    if (context.Request.Path == "/" && context.User.Identity?.IsAuthenticated != true)
    {
        context.Response.Redirect("/Welcome");
        return;
    }

    await next();
});

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireDashboardAuthorization() }
});

var recurringJobs = new (string Id, System.Linq.Expressions.Expression<Func<RecurringJobRunner, Task>> Job, string Cron)[]
{
    ("process-scores-tier-list",         r => r.PublishProcessScoresTiersList(),          "0 7 * * *"),
    ("calculate-scoring-difficulty",     r => r.PublishCalculateScoringDifficulty(),      "0 8 * * *"),
    ("update-weekly-charts",             r => r.PublishUpdateWeeklyCharts(),              "0 5 * * *"),
    ("rotate-daily-step",                r => r.PublishRotateDailyStep(),                 "0 5 * * *"),
    ("rebuild-leaderboards",             r => r.PublishRebuildLeaderboards(),             "20 5 * * *"),
    ("count-scores",                     r => r.PublishCountScores(),                     "10 */6 * * *"),
    ("measure-calculator-scores",        r => r.PublishMeasureCalculatorScores(),         "10 3 * * *"),
    ("process-pass-tier-list",           r => r.PublishProcessPassTierList(),             "30 9 * * *"),
    ("process-pumbility-tier-list",      r => r.PublishProcessPumbilityTierList(),        "30 10 * * *"),
    ("calculate-chart-letter-difficulties", r => r.PublishCalculateChartLetterDifficulties(), "0 10 * * *"),
    ("recalculate-chart-similarity",     r => r.PublishRecalculateChartSimilarity(),      "0 12 * * *"),
    ("rebuild-chart-pumbility-presence", r => r.PublishRebuildChartPresence(),            "30 12 * * *"),

    ("start-phoenix2-leaderboard-import", r => r.PublishStartPhoenix2LeaderboardImport(),  "30 16 * * 0"),
    ("finish-supplemented-roll-up",      r => r.PublishFinishSupplementedRollUp(),        "50 * * * *"),
    ("rebuild-hardmode-charts",          r => r.PublishRebuildHardmodeCharts(),           "0 18 * * 0"),
    ("try-schedule-mom",                 r => r.PublishTryScheduleMoM(),                  "0 11 * * *"),
    ("roll-season",                      r => r.PublishRollSeason(),                      "15 11 * * *"),
    ("rollup-season-stats",              r => r.PublishRollupSeasonStats(),               "45 10 * * *"),
    ("process-account-purges",           r => r.PublishProcessAccountPurges(),            "30 11 * * *"),
    ("rebuild-recaps",                   r => r.PublishRebuildRecaps(),                   "45 11 * * *"),
    ("crawl-piucenter",                  r => r.PublishCrawlPiuCenter(),                  "0 6 * * 1"),
    ("purge-player-highlights",          r => r.PublishPurgePlayerHighlights(),           "0 9 * * 0"),
    ("retry-webhook-deliveries",         r => r.PublishRetryDueWebhookDeliveries(),       "*/5 * * * *"),
    ("flush-overdue-score-batches",      r => r.PublishFlushOverdueScoreBatches(),        "*/5 * * * *"),
    ("check-discord-gateway",            r => r.PublishCheckDiscordGateway(),             "*/2 * * * *"),
    ("sweep-discord-roles",              r => r.PublishSweepDiscordRoles(),               "40 4 * * *"),
    ("prune-webhook-deliveries",         r => r.PublishPruneWebhookDeliveries(),          "0 8 * * *"),
    ("reset-deep-scans",                 r => r.PublishResetDeepScans(),                 "0 0 1 * *"),
    ("submit-translation-batches",       r => r.PublishSubmitTranslationBatches(),        "0 9 * * *"),
    ("collect-translation-batches",      r => r.PublishCollectTranslationBatches(),       "30 * * * *")
};
if (builder.Configuration["PreventRecurringJobs"] == "true")
{
    foreach (var (id, job, _) in recurringJobs)
        RecurringJob.AddOrUpdate(id, job, "0 0 1 1 *");
}
else
{
    foreach (var (id, job, cron) in recurringJobs)
        RecurringJob.AddOrUpdate(id, job, cron);
}

RecurringJob.RemoveIfExists("refresh-folder-share-cards");
RecurringJob.RemoveIfExists("purge-community-highlights");
RecurringJob.RemoveIfExists("process-pumbility-census");
RecurringJob.RemoveIfExists("start-leaderboard-import");

app.UseEndpoints(endpoints => { endpoints.MapControllers(); });


app.MapDefaultEndpoints();
app.MapStaticAssets();
app.MapRazorPages();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program
{
}
