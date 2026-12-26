using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

[Says("Whose bubbles, and which.")]
public sealed record FolderKind([property: Says("Which set of pictures.")] MixEnum Mix, [property: Says("`Single`, `Double` or `CoOp`.")] ChartType Type);
