namespace ScoreTracker.Domain.Records;

public enum BotGatewayState
{
    NotStarted,
    Connected,
    Disconnected
}

[ExcludeFromCodeCoverage]
public sealed record BotGatewayStatus(BotGatewayState State, TimeSpan DisconnectedFor)
{
    public static readonly BotGatewayStatus NotStarted = new(BotGatewayState.NotStarted, TimeSpan.Zero);
    public static readonly BotGatewayStatus Connected = new(BotGatewayState.Connected, TimeSpan.Zero);

    public static BotGatewayStatus DisconnectedSince(TimeSpan elapsed)
    {
        return new BotGatewayStatus(BotGatewayState.Disconnected, elapsed);
    }
}
