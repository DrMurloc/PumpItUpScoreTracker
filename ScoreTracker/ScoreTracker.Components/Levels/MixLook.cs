using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

[Says("What a `MixBar` tells its page.")]
public sealed record MixLook(
    [property: Says("The mixes that are looked at now, in the bar’s order: one, or a stretch.")] IReadOnlyList<MixEnum> Mixes,
    [property: Says("The thumb is still down and rests there. Let the list follow, and wait with what’s a step, such as the address: the release always comes, once, and then this is false.")] bool IsResting,
    [property: Says("Hand it on with the question for the list. It ends as soon as other mixes are looked at. Letting go where the thumb rested brings the same mixes and the same token: the question that’s on its way goes on.")] CancellationToken Until);
