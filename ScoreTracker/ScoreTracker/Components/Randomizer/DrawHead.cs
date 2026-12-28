using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record DrawHead(string? Rules, LyingDraw Lies, RenderFragment OfTheDraw);
