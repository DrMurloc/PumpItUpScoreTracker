using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Domain
{
    internal static class Typed
    {
        public static string? In(string? words, int mostLetters)
        {
            return words?.Trim() is { Length: > 0 } typed ? typed[..Math.Min(typed.Length, mostLetters)] : null;
        }

        public static Name AsAPreset(Name name)
        {
            return name.ToString().Length <= NamesOfDraws.MostLetters
                ? name
                : throw new RandomizerException($"A preset's name has {NamesOfDraws.MostLetters} letters at most.");
        }
    }
}
