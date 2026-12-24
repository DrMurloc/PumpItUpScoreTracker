using System.Text.RegularExpressions;
using ScoreTracker.Domain.Models;

namespace ScoreTracker.Recaps.Contracts;

public sealed record RecapPerson(Guid Id, string Name, Uri? Picture)
{
    private static readonly Regex Tag = new(@"(?<=\S)\s*#\d{4}$", RegexOptions.Compiled);

    public static RecapPerson Of(User user)
    {
        return new RecapPerson(user.Id, Tag.Replace(user.Name, string.Empty), user.ProfileImage);
    }
}
