using ScoreTracker.Domain.Records;

namespace ScoreTracker.Catalog.Domain.Patches;

internal sealed class UpdateBoards(IReadOnlyCollection<OfficialBoard> boards, IReadOnlyCollection<NoticeSong> songs, IReadOnlyDictionary<string, string>? koreanNames = null)
{
    private readonly ILookup<string, OfficialBoard> _boards = boards.ToLookup(board => SongKey.Of(board.Song));

    public IReadOnlyList<string> ToReadInKorean => songs.Select(OnlyOne).OfType<OfficialBoard>().Select(board => board.Id).ToArray();

    public UpdateBoards With(IReadOnlyDictionary<string, string> names) => new(boards, songs, names);

    public IReadOnlyList<OfficialBoard> Of(NoticeSong song) => _boards[SongKey.Of(song.Name)].ToArray();

    public IReadOnlyList<string> NamesOf(NoticeSong song) => Of(song).DistinctBy(board => (board.Song, board.Jacket)).Select(board => board.Song).ToArray();

    public OfficialBoard? OnlyOne(NoticeSong song) => NamesOf(song).Count == 1 ? Of(song)[0] : null;

    public string? KoreanNameOf(OfficialBoard? board) => board != null && koreanNames?.GetValueOrDefault(board.Id) is { Length: > 0 } name ? name : null;
}
