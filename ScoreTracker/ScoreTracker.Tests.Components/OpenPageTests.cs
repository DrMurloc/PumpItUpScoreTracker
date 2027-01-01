using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class OpenPageTests
{
    private static async Task<Exception?> AskAfterwardsAsync(bool isClosed, string question = "")
    {
        await using var site = new ServiceCollection().AddLogging().AddScoped<OpenPage>().AddMediatR(mediator =>
        {
            mediator.MediatorImplementationType = typeof(MediatorOfAPage);
            mediator.RegisterServicesFromAssembly(typeof(OpenPageTests).Assembly);
        }).BuildServiceProvider();
        var visit = site.CreateAsyncScope();
        var mediator = visit.ServiceProvider.GetRequiredService<IMediator>();
        Assert.Equal("an answer", await mediator.Send(new Question("")));
        if (isClosed) await visit.ServiceProvider.GetRequiredService<OpenPage>().OnCircuitClosedAsync(null!, CancellationToken.None);
        if (question.Length == 0) await visit.DisposeAsync();

        var asked = mediator.Send(new Question(question));
        var thrown = await Record.ExceptionAsync(() => asked);
        Assert.Equal(thrown is OperationCanceledException, asked.IsCanceled);
        return thrown;
    }

    [Fact]
    [Trait("Verifies", "ISSUES-006")]
    public async Task WhatAPageStillAsksAfterItsReaderLeftIsCalledOffAndNoError()
    {
        Assert.IsAssignableFrom<OperationCanceledException>(await AskAfterwardsAsync(true));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-006")]
    public async Task WithoutAReaderWhoLeftItStaysAnError()
    {
        Assert.IsType<ObjectDisposedException>(await AskAfterwardsAsync(false));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-006")]
    public async Task ATimeoutOfTheDatabaseStaysOneThoughTheReaderLeft()
    {
        Assert.IsType<TimeoutException>(await AskAfterwardsAsync(true, "a slow one"));
    }

    private sealed class Browser : JSRuntime
    {
        public Browser() => DefaultAsyncTimeout = TimeSpan.FromMilliseconds(1);

        protected override void BeginInvokeJS(long taskId, string identifier, string? argsJson, JSCallResultType resultType, long targetInstanceId)
        {
        }

        protected override void EndInvokeDotNet(DotNetInvocationInfo invocationInfo, in DotNetInvocationResult invocationResult)
        {
        }
    }

    private static async Task<Exception> ThrownByAsync(Func<Task> work) => (await Record.ExceptionAsync(work))!;

    public static async Task<IReadOnlyList<(Exception Thrown, bool IsLogged)>> WhatEnds()
    {
        var noAnswer = await ThrownByAsync(async () => await new Browser().InvokeVoidAsync("stop"));
        var aTimeout = await ThrownByAsync(() => Task.FromCanceled(new CancellationToken(true)));
        return
        [
            (new ReaderLeftException(aTimeout), false), (new JSDisconnectedException("Gone"), false), (noAnswer, false), (new AggregateException(noAnswer, new JSDisconnectedException("Gone")), false),
            (aTimeout, true), (new JSException("It broke"), true), (new AggregateException(noAnswer, aTimeout), true), (new ObjectDisposedException(nameof(IServiceProvider)), true)
        ];
    }

    [Fact]
    [Trait("Verifies", "ISSUES-006")]
    public async Task TheLogHearsOfEverythingButAReaderWhoLeft()
    {
        foreach (var (thrown, isLogged) in await WhatEnds())
        {
            var (provider, log) = (new Mock<ILoggerProvider>(), new Mock<ILogger>());
            provider.Setup(p => p.CreateLogger("A page")).Returns(log.Object);
            log.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

            new LogWithoutGoodbyes(new LoggerFactory([provider.Object])).CreateLogger("A page").LogError(thrown, "A save failed");

            Assert.True(isLogged == log.Invocations.Any(call => call.Method.Name == nameof(ILogger.Log)), thrown.ToString());
        }
    }

    private sealed record Question(string Words) : IRequest<string>;

    private sealed class Answers : IRequestHandler<Question, string>
    {
        public Task<string> Handle(Question request, CancellationToken cancellationToken) => request.Words.Length == 0 ? Task.FromResult("an answer") : Task.FromException<string>(new TimeoutException());
    }
}
