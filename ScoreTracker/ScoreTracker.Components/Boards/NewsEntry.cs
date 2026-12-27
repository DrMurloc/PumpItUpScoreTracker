using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

[Says("One entry of a `NewsRow`.")]
public sealed record NewsEntry(
    [property: Says("Which chart. Its mix decides the bubble and the grades.")] Chart Chart,
    [property: Says("What they got on it.")] ScoreEntry Score,
    [property: Says("The address of its board, best with their row lit there.")] string Href)
{
    [Says("Their place on it now.")]
    public int Place { get; init; }

    [Says("Of how many.")]
    public int Of { get; init; }
}
