using ScoreTracker.Randomizer.Contracts;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record OpeningDraw(OpenDraw Draw, bool IsKept = false, bool IsSuggested = false, bool CameByLink = false);
