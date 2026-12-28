using System.Text.RegularExpressions;
using ScoreTracker.Domain.Models;

namespace ScoreTracker.Recaps.Contracts;

public sealed partial record RecapPerson(Guid Id, string Name, Uri? Picture)
{
    public string? Country { get; init; }

    public static RecapPerson Of(User user)
    {
        return new RecapPerson(user.Id, WithoutItsNumber(user.Name), user.ProfileImage) { Country = user.Country?.ToString() };
    }

    public static RecapPerson OnABoard(string tag, Uri? picture)
    {
        return new RecapPerson(Guid.Empty, WithoutItsNumber(tag), picture);
    }

    private static string WithoutItsNumber(string name)
    {
        return Tag().Replace(name, string.Empty);
    }

    [GeneratedRegex(@"(?<=\S)\s*#\d{4}$", RegexOptions.None, 10_000)]
    private static partial Regex Tag();
}
