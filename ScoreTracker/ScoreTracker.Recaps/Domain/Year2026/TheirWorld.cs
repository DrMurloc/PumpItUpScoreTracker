using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class TheirWorld
{
    private const int PlacesListed = 8;

    public static InTheWorld? BehindWhatIsTold(CardSlide card, MoreSlide? more, Lines lines, PeopleTheyKnow people)
    {
        var told = card.Proofs.OfType<PlainProof.PlaceInTheWorld>().Select(place => (Guid?)place.ChartId).FirstOrDefault()
            ?? more?.Doors.OfType<MoreDoor.WorldFamous>().Select(door => (Guid?)door.ChartId).FirstOrDefault();
        if (told is not { } chartId) return null;

        var places = lines.PlacesInTheWorld(int.MaxValue).Select(place => place.Place).ToArray();
        var first = places.First(place => place.ChartId == chartId);
        var player = lines.Year.Year.Player;
        return new InTheWorld(places.Where(place => place != first).Prepend(first).Take(PlacesListed)
            .Select(place => new PlaceOnAChart(place.Place, place.ChartId)).ToArray())
        {
            Boards = player.WorldBoardsOfTheTime, BoardsStillThere = player.WorldBoards.Count,
            OthersInFirst = first.Place == 1 ? first.NamesInFirst - 1 : null,
            InFirstToo = first.Place == 1
                ? people.InOrder(lines.Morning.FirstPlaces.SharedBy(lines.Year.Year, chartId))
                : Array.Empty<Guid>()
        };
    }
}
