using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

[Says("A chart with every mix it was on.")]
public sealed record ChartTrail([property: Says("Which chart. Its step artist stands beside its bubble.")] Chart Chart, [property: Says("Its mixes, in any order.")] IReadOnlyList<TrailStop> Stops);
