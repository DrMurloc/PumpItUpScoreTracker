namespace ScoreTracker.Operations.Domain;

internal sealed class NoAnswerException(string why) : Exception(why);
