using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Application;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Commands;
using ScoreTracker.Operations.Domain;
using ScoreTracker.Operations.Wiring;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class RunLogTests : IAsyncLifetime
{
    private const string Daily = "0 9 * * *";
    private const string EveryFiveMinutes = "*/5 * * * *";
    private static readonly DateTimeOffset TheStart = new(2026, 12, 30, 9, 30, 0, TimeSpan.Zero);

    private readonly CancellationTokenSource _siteStops = new();
    private readonly Mock<IRunRepository> _runs = new();
    private readonly Mock<IDateTimeOffsetAccessor> _clock = new();
    private readonly List<RunRecord> _written = new();
    private readonly List<(RunRecord Run, bool IsWritten)> _told = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly WhatIsLogged _logged = new();
    private readonly Work _work = new();
    private readonly ServiceProvider _site;
    private readonly RunLog _log;
    private DateTimeOffset _now = TheStart;
    private Task _writing = Task.CompletedTask;

    public RunLogTests()
    {
        _clock.SetupGet(c => c.Now).Returns(() => _now);
        _runs.Setup(r => r.Save(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>())).Callback((RunRecord run, CancellationToken _) =>
        {
            lock (_written) _written.Add(run);
        }).Returns(Task.CompletedTask);

        _site = new ServiceCollection().AddLogging(logging => logging.AddProvider(_logged))
            .AddOperations()
            .AddSingleton(_runs.Object).AddSingleton(_clock.Object).AddSingleton(_work)
            .AddSingleton(services => new RunLog(services.GetRequiredService<CurrentStep>(), _runs.Object, _clock.Object,
                services.GetRequiredService<ILogger<RunLog>>()) { BeforeTheNextTry = TimeSpan.FromMilliseconds(10) })
            .AddMassTransit(bus =>
            {
                bus.AddConsumer<FirstStep>();
                bus.AddConsumer<SecondStep>();
                bus.AddConsumer<ThirdStep>();
                bus.AddConsumer<OneFeature.PurgeConsumer>();
                bus.AddConsumer<AnotherFeature.PurgeConsumer>();
                bus.AddConsumer<CannotBeMade>();
                bus.AddConsumer<PutsTheSecondOff>();
                bus.AddDelayedMessageScheduler();
                bus.UsingInMemory((context, cfg) =>
                {
                    cfg.UseRunLog(context);
                    cfg.ConfigureEndpoints(context);
                    cfg.UseDelayedMessageScheduler();
                });
            }).BuildServiceProvider();
        _log = _site.GetRequiredService<RunLog>();
    }

    public async Task InitializeAsync()
    {
        await _site.GetRequiredService<IBusControl>().StartAsync();
        _writing = _log.KeepWriting("457f06c0", Hear, _siteStops.Token);
    }

    public async Task DisposeAsync()
    {
        await _siteStops.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _writing);
        await _site.GetRequiredService<IBusControl>().StopAsync();
        await _site.DisposeAsync();
    }

    private IBus Bus => _site.GetRequiredService<IBus>();

    private PressHandler Presses => new(_log, Bus, _mediator.Object);

    private void Hear(RunRecord run)
    {
        lock (_written) _told.Add((run, _written.Any(each => each.Id == run.Id && each.EndedAt == run.EndedAt)));
    }

    private async Task RunJob(string job, object message, string cron = Daily)
    {
        var end = _log.BeginJob(job, cron);
        await Bus.Publish(message);
        end(null);
    }

    private async Task<RunRecord> Written(Func<RunRecord, bool> which)
    {
        for (var i = 0; i < 3000; i++)
        {
            lock (_written)
                if (_written.FirstOrDefault(which) is { } run)
                    return run;
            await Task.Delay(10);
        }

        throw new TimeoutException($"Not written down in 30 seconds. What was: {string.Join("; ", _written)}");
    }

    private Task<RunRecord> EndOf(string name) => Written(run => run.Name == name && run.EndedAt != null);

    private RunRecord[] AllOf(string name)
    {
        lock (_written) return _written.Where(run => run.Name == name).ToArray();
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-002")]
    public async Task ARunWithTwoConsumersGoesOnAfterOneCrashedUntilTheOtherIsDone()
    {
        var theOtherWorks = new TaskCompletionSource();
        _work.Of<OneFeature.PurgeConsumer>(() => throw new InvalidOperationException("boom"));
        _work.Of<AnotherFeature.PurgeConsumer>(() => theOtherWorks.Task);

        await RunJob("process-account-purges", new Purge());

        var crash = await Written(run => run.Errors.Count > 0);
        Assert.Null(crash.EndedAt);
        Assert.Equal(typeof(OneFeature.PurgeConsumer).FullName, Assert.Single(crash.Errors).Step);

        _now = TheStart.AddMinutes(4);
        theOtherWorks.SetResult();

        var end = await EndOf("process-account-purges");
        Assert.Equal((RunOutcome.Crashed, TheStart.AddMinutes(4)), (end.Outcome, end.EndedAt));
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-001")]
    [Trait("Verifies", "RUNLOG-003")]
    public async Task ACrashTwoStepsOnBelongsToTheJobAndKeepsWhatWentWrong()
    {
        _work.Of<FirstStep>(() => Bus.Publish(new Second()));
        _work.Of<SecondStep>(() => Bus.Publish(new Third()));
        _work.Of<ThirdStep>(() =>
        {
            _now = TheStart.AddSeconds(33);
            throw new KeyNotFoundException("The given key was not present in the dictionary.");
        });

        await RunJob("process-pass-tier-list", new First());

        var run = await EndOf("process-pass-tier-list");
        Assert.Equal((RunKind.Job, TheStart, RunOutcome.Crashed), (run.Kind, run.BeganAt, run.Outcome));
        var error = Assert.Single(run.Errors);
        Assert.Equal((typeof(ThirdStep).FullName, TheStart.AddSeconds(33), TimeSpan.FromSeconds(33), false), (error.Step, error.At, error.After, error.WentOn));
        Assert.Equal(("System.Collections.Generic.KeyNotFoundException", "The given key was not present in the dictionary."), (error.Kind, error.Message));
        Assert.Contains(nameof(ACrashTwoStepsOnBelongsToTheJobAndKeepsWhatWentWrong), error.Where);
        Assert.Equal(["process-pass-tier-list crashed in " + typeof(ThirdStep).FullName + " after 33 s: System.Collections.Generic.KeyNotFoundException: " +
                      "The given key was not present in the dictionary."], _logged.By<RunLog>());
    }

    [Theory]
    [Trait("Verifies", "RUNLOG-001")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WhatAHelperOrAnotherThreadPublishesBelongsToTheRunToo(bool isOnAnotherThread)
    {
        var helper = new Helper(Bus);
        _work.Of<FirstStep>(() => isOnAnotherThread ? Task.Run(() => helper.PublishTheSecond()) : helper.PublishTheSecond());
        _work.Of<SecondStep>(() => throw new InvalidOperationException("boom"));

        await RunJob("rollup-season-stats", new First());

        var run = await EndOf("rollup-season-stats");
        Assert.Equal(typeof(SecondStep).FullName, Assert.Single(run.Errors).Step);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-001")]
    [Trait("Verifies", "RUNLOG-002")]
    [Trait("Verifies", "RUNLOG-004")]
    public async Task AMessageForLaterNeitherHoldsTheRunOpenNorBelongsToIt()
    {
        var theRunHasEnded = new TaskCompletionSource();
        _work.Of<SecondStep>(async () =>
        {
            await theRunHasEnded.Task;
            throw new InvalidOperationException("boom");
        });

        await RunJob("try-schedule-mom", new PutTheSecondOff());

        Assert.Equal(RunOutcome.Finished, (await EndOf("try-schedule-mom")).Outcome);
        theRunHasEnded.SetResult();
        Assert.Equal(RunKind.OnItsOwn, (await EndOf(typeof(SecondStep).FullName!)).Kind);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-001")]
    [Trait("Verifies", "RUNLOG-002")]
    public async Task AMessageForLaterThatIsHandledWhileTheRunStillWorksDoesNotEndIt()
    {
        _work.Of<PutsTheSecondOff>(() => Bus.Publish(new Third()));
        _work.Of<SecondStep>(() => throw new InvalidOperationException("boom"));
        _work.Of<ThirdStep>(async () =>
        {
            await _logged.Until<RunLog>(1);
            _now = TheStart.AddMinutes(4);
            throw new InvalidOperationException("bang");
        });

        await RunJob("rebuild-leaderboards", new PutTheSecondOff());

        var run = await EndOf("rebuild-leaderboards");
        Assert.Equal((TheStart.AddMinutes(4), RunOutcome.Crashed), (run.EndedAt, run.Outcome));
        Assert.Equal(typeof(ThirdStep).FullName, Assert.Single(run.Errors).Step);
        Assert.Equal(RunKind.OnItsOwn, (await EndOf(typeof(SecondStep).FullName!)).Kind);
        await RunJob("count-scores", new ForNobody());
        await EndOf("count-scores");
        Assert.Single(AllOf("rebuild-leaderboards"), line => line.EndedAt != null);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-004")]
    public async Task WorkNobodyStartedIsWrittenDownOnlyWhenItCrashes()
    {
        _work.Of<SecondStep>(() => throw new InvalidOperationException("boom"));

        await Bus.Publish(new First());
        await _work.IsDone<FirstStep>();
        await Bus.Publish(new Second());

        var run = await EndOf(typeof(SecondStep).FullName!);
        Assert.Equal((RunKind.OnItsOwn, TheStart, RunOutcome.Crashed), (run.Kind, run.BeganAt, run.Outcome));
        Assert.Empty(AllOf(typeof(FirstStep).FullName!));
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-003")]
    public async Task AnErrorTheWorkLogsAndGoesOnAfterIsKeptAndLeavesTheRunFinished()
    {
        _work.Of<FirstStep>(() =>
        {
            _site.GetRequiredService<ILogger<Helper>>().LogError(new ArgumentException("No price for it"), "Season rollup failed for user {UserId}", 42);
            return Task.CompletedTask;
        });

        await RunJob("rollup-season-stats", new First());

        var run = await EndOf("rollup-season-stats");
        Assert.Equal(RunOutcome.Finished, run.Outcome);
        var error = Assert.Single(run.Errors);
        Assert.Equal(("System.ArgumentException", "No price for it", typeof(FirstStep).FullName, true), (error.Kind, error.Message, error.Step, error.WentOn));
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-003")]
    public async Task AnErrorThatIsLoggedAndThenThrownIsKeptOnceAsTheCrash()
    {
        _work.Of<FirstStep>(() =>
        {
            var error = new InvalidOperationException("boom");
            _site.GetRequiredService<ILogger<Helper>>().LogError(error, "The roll-up failed");
            throw new AggregateException(error);
        });

        await RunJob("finish-supplemented-roll-up", new First());

        Assert.False(Assert.Single((await EndOf("finish-supplemented-roll-up")).Errors).WentOn);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-002")]
    public async Task AConsumerThatCannotEvenBeMadeCrashesItsRun()
    {
        await RunJob("reset-deep-scans", new Unmakeable());

        Assert.Equal(typeof(CannotBeMade).FullName, Assert.Single((await EndOf("reset-deep-scans")).Errors).Step);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-002")]
    public async Task AMessageNobodyListensToHoldsNothingOpen()
    {
        await RunJob("count-scores", new ForNobody());

        Assert.Equal(RunOutcome.Finished, (await EndOf("count-scores")).Outcome);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-002")]
    public async Task AJobThatCannotHandItsWorkOverHasCrashed()
    {
        _log.BeginJob("count-scores", Daily)(new InvalidOperationException("No bus"));

        var run = await EndOf("count-scores");
        Assert.Equal((RunOutcome.Crashed, "No bus"), (run.Outcome, Assert.Single(run.Errors).Message));
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-001")]
    public async Task APressIsARunOfItsButtonAndEverythingItPublishes()
    {
        _work.Of<FirstStep>(() => throw new InvalidOperationException("boom"));

        var id = await Presses.Handle(new PressCommand("Drain now", new First(), new Second()), CancellationToken.None);

        var run = await EndOf("Drain now");
        Assert.Equal((id, RunKind.Press, RunOutcome.Crashed), (run.Id, run.Kind, run.Outcome));
        await _work.IsDone<SecondStep>();
        Assert.Null(_site.GetRequiredService<CurrentStep>().Value);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-001")]
    [Trait("Verifies", "ADMIN-011")]
    public async Task APressOfWhatIsDoneAtOnceIsARunToo()
    {
        var work = new AtOnce();
        _mediator.Setup(m => m.Send((object)work, It.IsAny<CancellationToken>())).Returns(async () =>
        {
            _now = TheStart.AddSeconds(2);
            await Bus.Publish(new First());
            return Unit.Value;
        });

        await Presses.Handle(new PressCommand("Clear Cache", work), CancellationToken.None);

        var run = await EndOf("Clear Cache");
        Assert.Equal((RunKind.Press, RunOutcome.Finished, TimeSpan.FromSeconds(2)), (run.Kind, run.Outcome, run.Longest));
        await _work.IsDone<FirstStep>();
    }

    [Fact]
    [Trait("Verifies", "ADMIN-011")]
    public async Task APressOfWhatIsDoneAtOnceAndFailsHasCrashed()
    {
        _mediator.Setup(m => m.Send((object)It.IsAny<AtOnce>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("boom"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Presses.Handle(new PressCommand("Clear Cache", new AtOnce()), CancellationToken.None));

        var run = await EndOf("Clear Cache");
        Assert.Equal((RunOutcome.Crashed, "boom"), (run.Outcome, Assert.Single(run.Errors).Message));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-011")]
    public async Task TheSiteHearsOfARunOnceItIsWrittenDownThatItBeganAndThatItEnded()
    {
        await RunJob("count-scores", new ForNobody());
        await RunJob("rebuild-leaderboards", new ForNobody());
        await EndOf("rebuild-leaderboards");

        lock (_written)
        {
            var counted = _told.Where(each => each.Run.Name == "count-scores").ToArray();
            Assert.Equal([false, true], counted.Select(each => each.Run.EndedAt != null));
            Assert.All(counted, each => Assert.True(each.IsWritten));
        }
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-006")]
    public async Task AStepTheSiteStopsInTheMiddleOfLeavesItsRunOpenForTheNextStart()
    {
        var step = _log.Begin("recalculate-chart-similarity", RunKind.Job);

        await Assert.ThrowsAsync<OperationCanceledException>(() => _log.Do(step, () => throw new OperationCanceledException(), new CancellationToken(true)));

        await RunJob("count-scores", new ForNobody());
        await EndOf("count-scores");
        Assert.All(AllOf("recalculate-chart-similarity"), run => Assert.Null(run.EndedAt));
        Assert.Empty(_logged.By<RunLog>());
    }

    [Theory]
    [Trait("Verifies", "RUNLOG-005")]
    [InlineData(EveryFiveMinutes, false, 1)]
    [InlineData(EveryFiveMinutes, true, 0)]
    [InlineData(Daily, false, 0)]
    public async Task OnlyAFinishedRunOfAJobThatRunsAllTheTimeJoinsItsDay(string cron, bool crashes, int joined)
    {
        _work.Of<FirstStep>(() => crashes ? throw new InvalidOperationException("boom") : Task.CompletedTask);

        await RunJob("retry-webhook-deliveries", new First(), cron);
        await EndOf("retry-webhook-deliveries");
        await RunJob("count-scores", new ForNobody());
        await EndOf("count-scores");

        _runs.Verify(r => r.AddToItsDay(It.Is<RunRecord>(run => run.Name == "retry-webhook-deliveries"), It.IsAny<CancellationToken>()), Times.Exactly(joined));
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-006")]
    [Trait("Verifies", "RUNLOG-008")]
    public async Task WithTheDatabaseGoneTheWorkGoesOnAndItsRowIsTriedAgainUntilItIsWritten()
    {
        var isGone = true;
        _runs.Setup(r => r.Save(It.IsAny<RunRecord>(), It.IsAny<CancellationToken>())).Returns((RunRecord run, CancellationToken _) =>
        {
            if (isGone) throw new InvalidOperationException("The database doesn't answer");
            lock (_written) _written.Add(run);
            return Task.CompletedTask;
        });

        await RunJob("rebuild-leaderboards", new First());
        await _work.IsDone<FirstStep>();
        await _logged.Until<RunLog>(1);
        _now = TheStart.AddHours(1);
        isGone = false;

        var run = await EndOf("rebuild-leaderboards");
        Assert.Equal((TheStart, RunOutcome.Finished), (run.BeganAt, run.Outcome));
        Assert.Contains("rebuild-leaderboards could not be written down", Assert.Single(_logged.By<RunLog>()));
        _runs.Verify(r => r.Start(TheStart, "457f06c0", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-007")]
    public async Task TheFirstRunOfADayThatEndsDropsWhatIsOlderThanNinetyDays()
    {
        foreach (var at in new[] { TheStart, TheStart.AddHours(2), TheStart.AddDays(1) })
        {
            _now = at;
            await RunJob("count-scores", new ForNobody());
            await Written(run => run.EndedAt == at);
        }

        await RunJob("the last one", new ForNobody());
        await EndOf("the last one");

        _runs.Verify(r => r.DeleteBefore(TheStart.AddDays(-90), It.IsAny<CancellationToken>()), Times.Once);
        _runs.Verify(r => r.DeleteBefore(TheStart.AddDays(-89), It.IsAny<CancellationToken>()), Times.Once);
        _runs.Verify(r => r.DeleteBefore(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    public sealed record First;

    public sealed record Second;

    public sealed record Third;

    public sealed record Purge;

    public sealed record Unmakeable;

    public sealed record ForNobody;

    public sealed record AtOnce : IRequest;

    public sealed record PutTheSecondOff;

    internal sealed class Helper(IBus bus)
    {
        public Task PublishTheSecond() => bus.Publish(new Second());
    }

    internal sealed class Work
    {
        private readonly Dictionary<Type, Func<Task>> _works = new();
        private readonly Dictionary<Type, TaskCompletionSource> _done = new();

        public void Of<TConsumer>(Func<Task> work) => _works[typeof(TConsumer)] = work;

        public Task IsDone<TConsumer>() => Done(typeof(TConsumer)).Task.WaitAsync(TimeSpan.FromSeconds(30));

        public async Task Do(Type consumer)
        {
            try
            {
                if (_works.TryGetValue(consumer, out var work)) await work();
            }
            finally
            {
                Done(consumer).TrySetResult();
            }
        }

        private TaskCompletionSource Done(Type consumer)
        {
            lock (_done) return _done.TryGetValue(consumer, out var done) ? done : _done[consumer] = new TaskCompletionSource();
        }
    }

    internal sealed class FirstStep(Work work) : IConsumer<First>
    {
        public Task Consume(ConsumeContext<First> context) => work.Do(GetType());
    }

    internal sealed class SecondStep(Work work) : IConsumer<Second>
    {
        public Task Consume(ConsumeContext<Second> context) => work.Do(GetType());
    }

    internal sealed class ThirdStep(Work work) : IConsumer<Third>
    {
        public Task Consume(ConsumeContext<Third> context) => work.Do(GetType());
    }

    internal sealed class PutsTheSecondOff(Work work, IMessageScheduler scheduler) : IConsumer<PutTheSecondOff>
    {
        public async Task Consume(ConsumeContext<PutTheSecondOff> context)
        {
            await scheduler.SchedulePublish(DateTime.UtcNow.AddMilliseconds(300), new Second());
            await work.Do(GetType());
        }
    }

    internal static class OneFeature
    {
        internal sealed class PurgeConsumer(Work work) : IConsumer<Purge>
        {
            public Task Consume(ConsumeContext<Purge> context) => work.Do(GetType());
        }
    }

    internal static class AnotherFeature
    {
        internal sealed class PurgeConsumer(Work work) : IConsumer<Purge>
        {
            public Task Consume(ConsumeContext<Purge> context) => work.Do(GetType());
        }
    }

    internal sealed class CannotBeMade : IConsumer<Unmakeable>
    {
        public CannotBeMade() => throw new InvalidOperationException("No such thing");

        public Task Consume(ConsumeContext<Unmakeable> context) => Task.CompletedTask;
    }

    private sealed class WhatIsLogged : ILoggerProvider
    {
        private readonly List<(string Category, string Line)> _errors = new();

        public string[] By<T>()
        {
            lock (_errors) return _errors.Where(error => error.Category == typeof(T).FullName).Select(error => error.Line).ToArray();
        }

        public async Task Until<T>(int lines)
        {
            for (var i = 0; i < 3000 && By<T>().Length < lines; i++) await Task.Delay(10);
        }

        public ILogger CreateLogger(string categoryName) => new Writer(categoryName, _errors);

        public void Dispose()
        {
        }

        private sealed class Writer(string category, List<(string, string)> errors) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel)) return;
                lock (errors) errors.Add((category, formatter(state, exception)));
            }
        }
    }
}
