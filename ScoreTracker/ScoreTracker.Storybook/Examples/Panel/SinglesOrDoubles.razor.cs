using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.Storybook.Frame;

namespace ScoreTracker.Storybook.Examples.Panel;

public sealed partial class SinglesOrDoubles
{
    private static readonly Choice<string>[] _types = [new("Singles", "Singles"), new("Doubles", "Doubles")];

    [CascadingParameter]
    public Holds<string> Type { get; set; } = null!;
}
