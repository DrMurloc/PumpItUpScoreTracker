using System.Diagnostics.CodeAnalysis;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

[ExcludeFromCodeCoverage]
public sealed record ShellViewModel(
    bool IsLoggedIn,
    Guid? UserId,
    string? DisplayName,
    string AvatarUrl,
    MixEnum CurrentMix,
    MixEnum ThemeMix,
    bool HasRecap,
    IReadOnlyList<TournamentRecord> HighlightedEvents,
    string ActivePath,
    string ReturnUrl)
{
    public string? LastFolder { get; init; }
}
