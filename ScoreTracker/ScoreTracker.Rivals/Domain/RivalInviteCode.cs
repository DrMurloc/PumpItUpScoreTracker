using System.Text;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Rivals.Domain;

internal readonly struct RivalInviteCode
{
    private const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

    private const int GroupSize = 4;
    private const int Groups = 3;
    private const int Length = GroupSize * Groups;

    private readonly string _code;

    private RivalInviteCode(string code)
    {
        _code = code;
    }

    public override string ToString()
    {
        return _code;
    }

    public static implicit operator string(RivalInviteCode code)
    {
        return code._code;
    }

    public static RivalInviteCode From(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidRivalInviteCodeException("The code was empty.");

        var stripped = new string(value.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        if (stripped.Length != Length)
            throw new InvalidRivalInviteCodeException($"A code is {Length} characters long.");
        if (stripped.Any(c => !Alphabet.Contains(c)))
            throw new InvalidRivalInviteCodeException("The code contains characters no code uses.");

        return new RivalInviteCode(Format(stripped));
    }

    public static bool TryParse(string? value, out RivalInviteCode result)
    {
        try
        {
            result = From(value);
            return true;
        }
        catch (InvalidRivalInviteCodeException)
        {
            result = default;
            return false;
        }
    }

    public static RivalInviteCode Generate(IRandomNumberGenerator random)
    {
        var characters = new char[Length];
        for (var i = 0; i < Length; i++) characters[i] = Alphabet[random.Next(Alphabet.Length)];
        return new RivalInviteCode(Format(new string(characters)));
    }

    private static string Format(string stripped)
    {
        var builder = new StringBuilder(Length + Groups - 1);
        for (var i = 0; i < Groups; i++)
        {
            if (i > 0) builder.Append('-');
            builder.Append(stripped, i * GroupSize, GroupSize);
        }

        return builder.ToString();
    }
}
