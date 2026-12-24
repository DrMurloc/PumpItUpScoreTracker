namespace ScoreTracker.Web.Components.Recaps.Words;

public sealed record Sentence(string Text, params IReadOnlyList<SaidValue> With);
