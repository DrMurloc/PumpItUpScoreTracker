using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Operations.Domain;

internal sealed record KnownCause(IssueCause Cause, params string[] Kinds)
{
    public static readonly IReadOnlyList<KnownCause> All =
    [
        new(IssueCause.SomebodyLeft, "JSDisconnectedException", "TaskCanceledException", "ObjectDisposedException", "OperationCanceledException"),
        new(IssueCause.OutOfMemory, "OutOfMemoryException"),
        new(IssueCause.SlowDatabase, "SqlException"),
        new(IssueCause.SlowDatabase, "Win32Exception") { Begins = ["Execution Timeout", "A severe error occurred on the current command"] },
        new(IssueCause.SilentPiuGame) { Places = ["PiuGameApi", "OfficialSiteClient", "HttpConnection+<SendAsync"] },
        new(IssueCause.SilentPiuGame, "SocketException", "AuthenticationException", "IOException", "HttpRequestException")
            { Begins = ["The SSL connection could not", "A connection attempt failed because the connected party did not properly respond"] },
        new(IssueCause.BareMixLink, "ArgumentNullException") { Begins = ["Value cannot be null. (Parameter 'localUrl')"] },
        new(IssueCause.LatePress, "InvalidOperationException", "ArgumentException", "JSException")
        {
            Begins =
            [
                "Error: There is no browser renderer", "There is no browser renderer", "Error: No element is currently associated", "No element is currently associated",
                "The renderer does not have a component", "Unable to focus an invalid element"
            ]
        },
        new(IssueCause.BrokenScript, "JSException"),
        new(IssueCause.NobodySignedIn, "UserNotLoggedInException", "AuthenticationFailureException"),
        new(IssueCause.DiscordReconnect, "GatewayReconnectException", "WebSocketException", "WebSocketClosedException"),
        new(IssueCause.DiscordRefusal, "HttpException") { Begins = ["The server responded with error 50013", "The server responded with error 50001"] }
    ];

    public IReadOnlyList<string> Begins { get; init; } = [];

    public IReadOnlyList<string> Places { get; init; } = [];

    public static IssueCause? Of(LoggedErrorRecord error) => All.FirstOrDefault(known => known.Fits(error))?.Cause;

    private bool Fits(LoggedErrorRecord error) =>
        (Kinds.Length == 0 || Kinds.Contains(error.Kind.Split('.')[^1])) &&
        (Begins.Count == 0 || Begins.Any(words => error.Text.StartsWith(words, StringComparison.OrdinalIgnoreCase))) &&
        (Places.Count == 0 || Places.Any(place => error.Place.Contains(place, StringComparison.OrdinalIgnoreCase)));
}
