using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Randomizer.Contracts
{
    [ExcludeFromCodeCoverage]
    public sealed record SavedRandomizerSettings(Name SettingsName, RandomSettings Settings,
        MixEnum Mix = MixEnum.Phoenix, DrawPlan? Plan = null, Guid? LinkId = null)
    {
        public const int MostOfATournament = 30;
        public const int MostOfAPlayer = 100;
    }
}
