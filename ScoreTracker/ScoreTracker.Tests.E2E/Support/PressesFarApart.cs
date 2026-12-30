namespace ScoreTracker.Tests.E2E.Support;

internal static class PressesFarApart
{
    public const string Script = "let passed = 0; Object.defineProperty(Event.prototype, 'timeStamp', { get() { return this.at ??= performance.now() + (passed += 1000); } });";
}
