using System.Text.RegularExpressions;
using ScoreTracker.Domain.Models;

namespace ScoreTracker.Recaps.Contracts;

public sealed partial record RecapPerson(Guid Id, string Name, Uri? Picture)
{
    public string? Country { get; init; }

    public static RecapPerson Of(User user)
    {
        return new RecapPerson(user.Id, Tag().Replace(user.Name, string.Empty), user.ProfileImage)
            { Country = user.Country?.ToString() };
    }

    [GeneratedRegex(@"(?<=\S)\s*#\d{4}$", RegexOptions.None, 10_000)]
    private static partial Regex Tag();
}
