using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Domain;

namespace ScoreTracker.Operations.Application;

internal sealed class TelemetryReader(ITelemetryClient client, IDateTimeOffsetAccessor clock, ILogger<TelemetryReader> logger)
{
    private static readonly TimeSpan HeldFor = TimeSpan.FromMinutes(5);

    private readonly Lock _gate = new();
    private (DateTimeOffset At, Task<TelemetryRecord?> Answer)? _held;

    internal TimeSpan Patience { get; init; } = TimeSpan.FromSeconds(10);

    public Task<TelemetryRecord?> Read(bool again)
    {
        lock (_gate)
        {
            var now = clock.Now;
            if (_held is { } held && now - held.At <= HeldFor && !(again && held.Answer is { IsCompleted: true, Result: null })) return held.Answer;
            var answer = Task.Run(AskAsync);
            _held = (now, answer);
            return answer;
        }
    }

    private async Task<TelemetryRecord?> AskAsync()
    {
        using var patience = new CancellationTokenSource(Patience);
        try
        {
            var answer = await client.Read(patience.Token).WaitAsync(patience.Token);
            if (answer.LastHours(clock.Now, 2).Any(hour => hour.Slowest != null)) return answer;
            logger.LogWarning("The telemetry holds nothing of the last hour");
        }
        catch (Exception e)
        {
            logger.LogWarning("The telemetry did not answer: {Why}", e is NoAnswerException ? e.Message : e.GetType().Name);
        }

        return null;
    }
}
