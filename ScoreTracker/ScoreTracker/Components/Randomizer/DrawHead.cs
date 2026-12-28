using Microsoft.AspNetCore.Components;
using ScoreTracker.Randomizer.Contracts;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record DrawHead(string? Rules, OpenDraw Draw, string InLines, RenderFragment OfTheDraw);
