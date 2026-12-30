namespace ScoreTracker.Components;

public sealed class RefusedException(string why) : Exception(why);
