using Microsoft.Extensions.Configuration;
var builder = DistributedApplication.CreateBuilder(args);

var saPassword = builder.AddParameter("sql-password", builder.Configuration["Sql:Password"]!);
var sqlPort = int.Parse(builder.Configuration["Sql:HostPort"]!);

var sql = builder.AddSqlServer("sql", saPassword, port: sqlPort)
    .WithImageTag("2025-latest")
    .WithDataVolume("scoretracker-sql-data")
    .WithLifetime(ContainerLifetime.Persistent);

var database = sql.AddDatabase("ScoreTracker");

var web = builder.AddProject<Projects.ScoreTracker_Web>("web")
    .WithExternalHttpEndpoints()
    .WithEnvironment("SQL__ConnectionString", database)
    .WithEnvironment("ProdSync__BaseUrl", builder.Configuration["ProdSync:BaseUrl"] ?? "https://piuscores.arroweclip.se")
    .WithEnvironment("AutoMigrate", "true")
    .WithEnvironment("DevAuth__Enabled", "true")
    .WithEnvironment("CommunityTools__AllowPrivateWebhookTargets", "true")
    .WithEnvironment("CommunityTools__AllowPublicWebhookTargets", "false")
    .WaitFor(database);

string[] forwardedSections =
    ["Discord", "Google", "Facebook", "AzureBlob", "Sendgrid", "KeyVault", "PiuGame", "ClaudeApi", "Translations", "Telemetry", "YouTube", "StepFiles"];
foreach (var sectionName in forwardedSections)
foreach (var entry in builder.Configuration.GetSection(sectionName).AsEnumerable())
    if (entry.Value is not null)
        web.WithEnvironment(entry.Key.Replace(":", "__"), entry.Value);

builder.Build().Run();
