using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components;

public abstract class ImportTestBase : ComponentTestBase
{
    protected static readonly Guid Me = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private static readonly StoredCredentialBlob Saved = new(Guid.NewGuid(), "sealed", 0);

    protected ImportTestBase()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(Me, "PlayerFour", true, null, new Uri("https://piu.test/avatar.png"), null));
        Device.Setup(d => d.Read(It.IsAny<CancellationToken>())).ReturnsAsync(() => OnDevice);
        Device.Setup(d => d.Write(It.IsAny<StoredCredentialBlob>(), It.IsAny<CancellationToken>()))
            .Callback((StoredCredentialBlob blob, CancellationToken _) => OnDevice = blob).Returns(Task.CompletedTask);
        Device.Setup(d => d.Clear(It.IsAny<CancellationToken>())).Callback(() => OnDevice = null)
            .Returns(Task.CompletedTask);
        UiSettings.Setup(u => u.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync((string key, CancellationToken _, Guid? _) => Settings.GetValueOrDefault(key));
        UiSettings.Setup(u => u.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string key, string value, CancellationToken _) => Settings[key] = value)
            .Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<GetGameCardsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<GameCardRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<StoreImportCredentialCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StoredImportCredential(Guid.NewGuid(), "sealed"));
        GivenTheAnswer(ImportStartOutcome.Started);
        Services.AddSingleton(Device.Object);
        Services.AddSingleton<IUiNotificationHub>(Hub);
        Services.AddSingleton(Log.Object);
        Services.AddScoped<BrokenScorePreference>();
        Services.AddTransient<ScoreImport>();
    }

    protected UiNotificationHub Hub { get; } = new();

    protected Mock<IImportCredentialClientStore> Device { get; } = new();

    protected Mock<ILogger<ScoreImport>> Log { get; } = new();

    protected Dictionary<string, string> Settings { get; } = new();

    protected StoredCredentialBlob? OnDevice { get; private set; }

    protected void GivenASavedLogin(string? gameTag = "FOURMAIN")
    {
        OnDevice = Saved;
        if (gameTag != null) Settings["GameTag"] = gameTag;
    }

    protected void GivenTheDeviceHasForgotten()
    {
        OnDevice = null;
    }

    protected void GivenTheAnswer(ImportStartOutcome outcome, TimeSpan? retryAfter = null)
    {
        Mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportStartResult(outcome, retryAfter));
    }

    protected TaskCompletionSource<ImportStartResult> GivenAnAnswerThatTakesItsTime()
    {
        var answer = new TaskCompletionSource<ImportStartResult>();
        Mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()))
            .Returns(answer.Task);
        return answer;
    }

    protected void GivenThatTheSignInEndsIn(Exception exception)
    {
        Mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);
    }

    protected Task HearAsync(string status, int scores = 0, MixEnum mix = MixEnum.Phoenix2)
    {
        return Hub.PublishAsync(UiTopics.User(Me), new ImportStatusUpdatedEvent(Me, status,
            Enumerable.Range(0, scores).Select(_ => new RecordedPhoenixScore(Guid.NewGuid(), 987000, PhoenixPlate.SuperbGame,
                false, DateTimeOffset.UnixEpoch)).ToArray(), mix));
    }

    protected Task HearAnErrorAsync(string error, MixEnum mix = MixEnum.Phoenix2)
    {
        return Hub.PublishAsync(UiTopics.User(Me), new ImportStatusErrorEvent(Me, error, mix));
    }

    protected void NothingIsKept()
    {
        Mediator.Verify(m => m.Send(It.IsAny<StoreImportCredentialCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.Null(OnDevice);
    }

    protected string WhatWasLogged()
    {
        var entry = Assert.Single(Log.Invocations, i => i.Method.Name == nameof(ILogger.Log));
        Assert.Equal(LogLevel.Error, entry.Arguments[0]);
        return $"{entry.Arguments[2]} {entry.Arguments[3]}";
    }
}
