using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class TheCard(Lines lines, Told told)
{
    private const int LinesOfACard = 3;
    private const int LinesBeforeAChart = 2;
    private const int GoodPlace = 20;
    private const int HeldByFew = 60;
    private const int HeldByNotTooMany = 350;
    private const int PeopleWorthTelling = 10;

    private static readonly IReadOnlyList<(Badge2026 One, Badge2026 Other)> Opposites = new[]
    {
        (Badge2026.GoesDownSwinging, Badge2026.ExitStageBreak), (Badge2026.TheUsualPlease, Badge2026.NoSecondDates),
        (Badge2026.RoughGameGoodTime, Badge2026.SightreadOrSecretPractice),
        (Badge2026.RoughGameGoodTime, Badge2026.ItsCalledGreatForAReason),
        (Badge2026.RoughGameGoodTime, Badge2026.IfAtFirstYouDontSss), (Badge2026.AreWeThereYet, Badge2026.PlacesToBe),
        (Badge2026.DoYouWorkHere, Badge2026.JustOneCredit), (Badge2026.WhatsTheOtherPadFor, Badge2026.WhosGotPlayer2),
        (Badge2026.NewSongSmell, Badge2026.BanYaRaisedYouRight)
    };

    private readonly List<Line> _taken = new();

    private bool NamesAChart => _taken.Any(line => line.NamesASingleOrDouble);

    public CardSlide PutTogether()
    {
        TakeTheirPlaceInTheWorld();
        Take(lines.FeetAgainstHands(), LinesOfACard);
        Take(lines.HardestPass(), 1);
        TakeEach(lines.AchievementsFromTheRarest(HeldByFew, told), () => LinesBeforeAChart);
        TakeEach(lines.BadgesFromTheHighest(), () => NamesAChart ? LinesOfACard : LinesBeforeAChart);
        if (!NamesAChart) Take(lines.HardestPass(), LinesOfACard);
        TakeEach(lines.BadgesFromTheHighest(), () => LinesOfACard);
        TakeEach(lines.AchievementsFromTheRarest(HeldByNotTooMany, told), () => LinesOfACard);
        Take(lines.AheadOf(PeopleWorthTelling), LinesOfACard);
        Take(lines.HardestPass(), LinesOfACard);
        Take(lines.BestScore(), LinesOfACard);
        Take(lines.ChartsPassed(), LinesOfACard);
        return new CardSlide(_taken.Select(line => line.Proof).ToArray());
    }

    private void TakeTheirPlaceInTheWorld()
    {
        var place = lines.PlacesInTheWorld(GoodPlace).Take(1)
            .Select(place => new Line(new PlainProof.PlaceInTheWorld(place.Place.Place, place.Chart.Id), place.Chart)).FirstOrDefault();
        if (Take(place, LinesOfACard)) told.HasTheirPlaceInTheWorld = true;
    }

    private void TakeEach(IEnumerable<Line> each, Func<int> until)
    {
        foreach (var line in each) Take(line, until());
    }

    private bool Take(Line? line, int until)
    {
        if (line == null || _taken.Count >= until || (line.Chart != null && told.Has(line.Chart.Song))
            || _taken.Any(taken => IsTheSameOrTheOpposite(taken, line)))
            return false;

        _taken.Add(line);
        told.Add(line.Chart?.Song);
        if (line.Badge is { } badge) told.Badges.Add(badge);
        if (line.Achievement is { } achievement) told.Add(achievement);
        if (line.Artist is { } artist) told.AddArtist(artist);
        if (line.Proof is PlainProof.HardestPass) told.HasTheirHardestPass = true;
        return true;
    }

    private static bool IsTheSameOrTheOpposite(Line taken, Line line)
    {
        return taken.Proof.GetType() == line.Proof.GetType()
            || Opposites.Any(pair => (pair.One == taken.Badge && pair.Other == line.Badge)
                || (pair.Other == taken.Badge && pair.One == line.Badge))
            || AreMissesAndNoMisses(taken, line) || AreMissesAndNoMisses(line, taken);
    }

    private static bool AreMissesAndNoMisses(Line one, Line other)
    {
        return one.Badge == Badge2026.LeftItOnRead && other.Achievement == Achievement2026.NoArrowLeftBehind;
    }
}
