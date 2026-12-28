using System.Globalization;

namespace ScoreTracker.Randomizer.Contracts
{
    public static class NamesOfDraws
    {
        public const int MostLetters = 100;
        public const int MostOfWhosPlaying = 250;

        private const int MostDigits = 9;
        private const string BeforeTheNumber = " #";

        public static string NumberedFor(string name)
        {
            var most = MostLetters - BeforeTheNumber.Length - MostDigits;
            var named = name.Trim();
            return $"{(named.Length > most ? named[..most].TrimEnd() : named)}{BeforeTheNumber}";
        }

        public static string NextFor(string name, IEnumerable<string?> names)
        {
            var numbered = NumberedFor(name);
            return $"{numbered}{1 + names.OfType<string>().Select(NumberOf).Append(0).Max()}";

            int NumberOf(string other)
            {
                return other.StartsWith(numbered, StringComparison.OrdinalIgnoreCase) &&
                       other.Length - numbered.Length <= MostDigits &&
                       int.TryParse(other.AsSpan(numbered.Length), NumberStyles.None, CultureInfo.InvariantCulture,
                           out var number)
                    ? number
                    : 0;
            }
        }
    }
}
