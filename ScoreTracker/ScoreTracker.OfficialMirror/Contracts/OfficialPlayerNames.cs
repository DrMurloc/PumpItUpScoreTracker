namespace ScoreTracker.OfficialMirror.Contracts;

public static class OfficialPlayerNames
{
    public static string Human(string username)
    {
        var hash = username.IndexOf('#');
        return hash > 0 ? username[..hash] : username;
    }

    public static string Discriminator(string username)
    {
        var hash = username.IndexOf('#');
        return hash > 0 ? username[hash..] : string.Empty;
    }
}
