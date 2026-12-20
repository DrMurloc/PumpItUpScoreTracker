using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.ChartComments.Infrastructure;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ChartCommentAudienceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 8, 8, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Chart = Guid.Parse("cccccccc-0000-0000-0000-00000000000c");
    private static readonly Guid Club = Guid.Parse("aaaaaaaa-0000-0000-0000-00000000000a");
    private static readonly Guid OtherClub = Guid.Parse("bbbbbbbb-0000-0000-0000-00000000000b");

    private readonly Guid _decoy = Guid.NewGuid();
    private readonly SqlServerFixture _fixture;
    private readonly Guid _stranger = Guid.NewGuid();

    public ChartCommentAudienceTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    private EFCommentRepository Repository => new(_fixture.DbContextFactory);

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();

        await Save(Comment.Post(Chart, _decoy, CommentAudience.Private, "left foot leads the 2:01 drill", Now));
        await Save(Comment.Post(Chart, _decoy, CommentAudience.Community(Club), "club only", Now));
        await Save(Comment.Post(Chart, _decoy, CommentAudience.Public, "public and fine", Now));
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    [Theory]
    [InlineData(CommentSort.Top)]
    [InlineData(CommentSort.Newest)]
    [Trait("Verifies", "NOTE-001")]
    public async Task AStrangersQueryNeverReturnsANoteOnAnyScopeOrSort(CommentSort sort)
    {
        foreach (var audience in new[]
                 {
                     CommentAudience.Public, CommentAudience.Private, CommentAudience.Community(Club),
                     CommentAudience.Community(OtherClub)
                 })
        {
            var rows = await Repository.GetForChart(Chart, audience, _stranger, sort, 20);

            Assert.DoesNotContain(rows, row => row.Text.Contains("left foot", StringComparison.Ordinal));
        }
    }

    [Fact]
    [Trait("Verifies", "NOTE-001")]
    public async Task TheNotesScopeReturnsOnlyYourOwn()
    {
        await Save(Comment.Post(Chart, _stranger, CommentAudience.Private, "my own note", Now));

        var mine = await Repository.GetForChart(Chart, CommentAudience.Private, _stranger, CommentSort.Top, 20);

        var row = Assert.Single(mine);
        Assert.Equal("my own note", row.Text);
        Assert.Equal(_stranger, row.UserId);
    }

    [Fact]
    [Trait("Verifies", "NOTE-001")]
    public async Task ASignedOutReaderGetsNothingRatherThanEverybodysNotes()
    {
        Assert.Empty(await Repository.GetForChart(Chart, CommentAudience.Private, Guid.Empty,
            CommentSort.Top, 20));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-002")]
    public async Task ACommunityScopeDoesNotBleedBetweenClubs()
    {
        var here = await Repository.GetForChart(Chart, CommentAudience.Community(Club), _stranger,
            CommentSort.Top, 20);
        var elsewhere = await Repository.GetForChart(Chart, CommentAudience.Community(OtherClub),
            _stranger, CommentSort.Top, 20);

        Assert.Single(here);
        Assert.Empty(elsewhere);
    }

    [Fact]
    [Trait("Verifies", "NOTE-001")]
    public async Task CountRootsCountsWithTheSameGateTheReadUses()
    {
        Assert.Equal(0, await Repository.CountRoots(Chart, CommentAudience.Private, _stranger));
        Assert.Equal(1, await Repository.CountRoots(Chart, CommentAudience.Private, _decoy));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-006")]
    public async Task RepliesComeBackWholeAndOrderedOldestFirst()
    {
        var root = Comment.Post(Chart, _stranger, CommentAudience.Public, "root", Now);
        await Save(root);
        await Save(Comment.Reply(root, _decoy, "first", Now));
        await Save(Comment.Reply(root, _stranger, "second", Now.AddMinutes(5)));

        var rows = await Repository.GetForChart(Chart, CommentAudience.Public, _stranger, CommentSort.Newest, 20);
        var replies = rows.Where(r => r.ParentCommentId == root.Id).ToArray();

        Assert.Equal(new[] { "first", "second" }, replies.Select(r => r.Text));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-006")]
    [Trait("Verifies", "COMMENT-007")]
    public async Task TopOrdersByVotesAndPagingBoundsRootsWithoutTruncatingAThread()
    {
        var quiet = Comment.Post(Chart, _stranger, CommentAudience.Public, "quiet", Now);
        var loud = Comment.Post(Chart, _stranger, CommentAudience.Public, "loud", Now);
        await Save(quiet);
        await Save(loud);
        await Repository.AddVote(loud.Id, _decoy, Now);
        await Save(Comment.Reply(loud, _decoy, "answering the loud one", Now));

        var rows = await Repository.GetForChart(Chart, CommentAudience.Public, _stranger, CommentSort.Top, 1);

        var root = Assert.Single(rows, r => r.ParentCommentId == null);
        Assert.Equal(loud.Id, root.Id);
        Assert.Equal(1, root.Votes);
        Assert.Single(rows, r => r.ParentCommentId == loud.Id);
    }

    [Fact]
    [Trait("Verifies", "COMMENT-014")]
    public async Task AVoteIsCountedOnceHoweverManyTimesItArrives()
    {
        var comment = Comment.Post(Chart, _stranger, CommentAudience.Public, "voted", Now);
        await Save(comment);

        await Repository.AddVote(comment.Id, _decoy, Now);
        await Repository.AddVote(comment.Id, _decoy, Now.AddSeconds(1));

        var row = Assert.Single(await Repository.GetForChart(Chart, CommentAudience.Public, _decoy,
            CommentSort.Top, 20), r => r.Id == comment.Id);
        Assert.Equal(1, row.Votes);
        Assert.True(row.ViewerVoted);
    }

    private Task Save(Comment comment)
    {
        return Repository.Save(comment);
    }
}
