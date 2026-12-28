using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Communities.Application
{
    internal static class PresetNames
    {
        private const int MostLettersOfAChoice = 100;

        public static IEnumerable<string> Offer(IReadOnlyList<SavedRandomizerSettings> presets, string typed)
        {
            return NewestFirst(presets).Where(preset => Name(preset).Contains(typed, StringComparison.OrdinalIgnoreCase))
                .OrderBy(Name).Select(preset => NameIn(presets, preset));
        }

        public static SavedRandomizerSettings? Find(IReadOnlyList<SavedRandomizerSettings> presets, string picked)
        {
            var all = NewestFirst(presets).ToArray();
            return all.FirstOrDefault(preset => AreTheSame(NameIn(presets, preset), picked)) ??
                   all.FirstOrDefault(preset => AreTheSame(Name(preset), picked));
        }

        private static string NameIn(IReadOnlyList<SavedRandomizerSettings> presets, SavedRandomizerSettings preset)
        {
            var name = Name(preset);
            var mix = presets.Count(other => AreTheSame(Name(other), name)) > 1 ? $" ({preset.Mix.GetName()})" : "";
            return name[..Math.Min(name.Length, MostLettersOfAChoice - mix.Length)] + mix;
        }

        private static IEnumerable<SavedRandomizerSettings> NewestFirst(IEnumerable<SavedRandomizerSettings> presets)
        {
            return presets.OrderByDescending(preset => preset.Mix.DisplayOrder());
        }

        private static string Name(SavedRandomizerSettings preset)
        {
            return preset.SettingsName;
        }

        private static bool AreTheSame(string one, string other)
        {
            return string.Equals(one.Trim(), other.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
