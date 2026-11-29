namespace ScoreTracker.Domain.SecondaryPorts;

public interface ILocalizedTextAccessor
{
    string Get(string? culture, string key);

    string Get(string? culture, string key, params object[] args);
}
