using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Components.Recaps.Parts;

public static class Signs
{
    public static IEnumerable<Sign> On(RecapDeck deck)
    {
        var achievements = deck.Card?.Proofs.OfType<AchievementProof>().Select(Of) ?? Array.Empty<Sign>();
        return SignArt.Types.Values.Concat(SignArt.KindsOfYear.Values).Concat(achievements).DistinctBy(sign => sign.Id);
    }

    public static Sign Of(AchievementProof proof)
    {
        return SignArt.Achievements[proof.GetType()];
    }
}
