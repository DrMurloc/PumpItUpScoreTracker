using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Year2026.Words;

namespace ScoreTracker.Web.Components.Recaps.Parts;

public static class Signs
{
    public static IEnumerable<Sign> On(OpenedRecap recap)
    {
        var achievements = recap.HasPagesOfTheThings
            ? SignArt.Achievements.Values
            : recap.Deck.Card?.Proofs.OfType<AchievementProof>().Select(Of) ?? [];
        var doors = recap.Deck.More?.Doors.Select(door => DoorSigns.All[door.GetType()]) ?? [];
        return SignArt.Types.Values.Concat(SignArt.KindsOfYear.Values).Append(SignArt.Shoes).Append(SignArt.Foot)
            .Append(SignArt.Hand).Concat(achievements).Concat(doors).DistinctBy(sign => sign.Id);
    }

    public static Sign Of(AchievementProof proof)
    {
        return SignArt.Achievements[proof.Achievement()];
    }
}
