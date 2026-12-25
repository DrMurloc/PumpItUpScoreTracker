using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Year2026.Words;

namespace ScoreTracker.Web.Components.Recaps.Parts;

public static class Signs
{
    public static IEnumerable<Sign> On(OpenedRecap recap)
    {
        var onTheCard = recap.Deck.Card?.Proofs.OfType<AchievementProof>().Select(Of) ?? Array.Empty<Sign>();
        var achieved = recap.EverybodySeen.SelectMany(person => recap.SummaryOf(person.Id)?.Achievements.Keys ?? [])
            .Distinct().Select(achievement => SignArt.Achievements[achievement]);
        return SignArt.Types.Values.Concat(SignArt.KindsOfYear.Values).Append(SignArt.Shoes).Append(SignArt.Foot)
            .Append(SignArt.Hand).Concat(onTheCard).Concat(achieved).DistinctBy(sign => sign.Id);
    }

    public static Sign Of(AchievementProof proof)
    {
        return SignArt.Achievements[proof.Achievement()];
    }
}
