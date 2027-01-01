using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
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

    [Theory]
    [Trait("Verifies", "ISSUES-006")]
    [InlineData(typeof(ReaderLeftException), 0)]
    [InlineData(typeof(JSDisconnectedException), 0)]
    [InlineData(typeof(TaskCanceledException), 1)]
    [InlineData(typeof(JSException), 1)]
    public void TheLogHearsOfEverythingButAReaderWhoLeft(Type kind, int lines)
    {
        var (loggers, log) = (new Mock<ILoggerFactory>(), new Mock<ILogger>());
        loggers.Setup(l => l.CreateLogger(It.IsAny<string>())).Returns(log.Object);

        new LoggerOfAPage<OpenPageTests>(loggers.Object).LogError(kind == typeof(ReaderLeftException) ? new ReaderLeftException(new Exception()) : (Exception)Activator.CreateInstance(kind, "An example")!, "A save failed");

        Assert.Equal(lines, log.Invocations.Count(call => call.Method.Name == nameof(ILogger.Log)));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-006")]
    public async Task AScriptAskedAfterTheReaderLeftIsCalledOffAndOneThatFailsStaysAnError()
    {
        var asked = OpenPage.TellAsync(() => throw new JSDisconnectedException("Gone"));

        await Assert.ThrowsAsync<ReaderLeftException>(() => asked);
        Assert.True(asked.IsCanceled);
        await Assert.ThrowsAsync<JSException>(() => OpenPage.AskAsync<string>(() => throw new JSException("It broke")));
    }

    private sealed record Question(string Words) : IRequest<string>;

    private sealed class Answers : IRequestHandler<Question, string>
    {
        public Task<string> Handle(Question request, CancellationToken cancellationToken) => request.Words.Length == 0 ? Task.FromResult("an answer") : Task.FromException<string>(new TimeoutException());
    }
}
