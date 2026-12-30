using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public sealed class SampleTalk(IReadOnlyDictionary<string, IReadOnlyList<CommentItem>> starts)
{
    private static readonly IReadOnlyDictionary<string, string> OfTheBracketRun = new Dictionary<string, string>
    {
        ["es"] = "La racha de brackets. Me agarro de la barra esos ocho compases y la suelto justo después.",
        ["fr"] = "Le passage en brackets. Je tiens la barre pendant ces huit mesures et je lâche juste après.",
        ["ko"] = "브래킷 구간이에요. 이 여덟 마디만 바를 잡고 바로 놓습니다.",
        ["pt"] = "A sequência de brackets. Seguro a barra nesses oito compassos e solto logo depois."
    };

    private readonly Dictionary<string, IReadOnlyList<CommentItem>> _all = starts.ToDictionary(each => each.Key, each => each.Value);

    public static SampleTalk AboutGargoyle() => new(new Dictionary<string, IReadOnlyList<CommentItem>>
    {
        [SampleComments.Public.Id] = [SampleComments.Shoes with { Likes = 0 }, SampleComments.DrawnFeet, SampleComments.FromKorean, SampleComments.Answered, SampleComments.TheBracketRun],
        [SampleComments.Notes.Id] = SampleComments.YourNotes,
        [SampleComments.BayAreaPump.Id] = [SampleComments.By(SamplePlayers.Luzia, "The right machine reads the corners better. Take that one for the bracket run.", 4) with { Likes = 3, Second = 48.25m }, SampleComments.By(SamplePlayers.Maplebar, "Anyone up for this one on Saturday?", 2 * 24) with { Likes = 1 }],
        [SampleComments.Yours[3].Id] = [SampleComments.By(SamplePlayers.Jonas, "This is the decider on Friday.", 24) with { Likes = 4, May = SampleComments.WhereYouCantPost }]
    });

    public IReadOnlyList<CommentItem> In(Audience audience, CommentOrder order, string? language = null)
    {
        var all = _all.GetValueOrDefault(audience.Id, []);
        return (order == CommentOrder.Top && !audience.IsNotes ? all.OrderByDescending(comment => comment.Likes) : all.AsEnumerable()).Select(comment => InTongue(comment, language)).ToArray();
    }

    public void Take(CommentAct act, Audience audience)
    {
        var words = SampleComments.Words(act.Text);
        var all = _all.GetValueOrDefault(audience.Id, []);
        _all[audience.Id] = act.Deed switch
        {
            CommentDeed.Post => [audience.IsNotes ? SampleComments.Note(act.Text) : SampleComments.FromYou(act.Text), .. all],
            CommentDeed.Answer => Change(comment => comment with { Answers = [.. comment.Answers, SampleComments.FromYou(act.Text) with { May = SampleComments.OnANote }] }),
            CommentDeed.Edit => Change(comment => comment with { Words = words, IsEdited = true }),
            CommentDeed.Like => Change(comment => comment with { Likes = comment.Likes + 1, IsLiked = true }),
            CommentDeed.TakeLikeBack => Change(comment => comment with { Likes = comment.Likes - 1, IsLiked = false }),
            CommentDeed.Delete => Without(CommentGone.Deleted),
            CommentDeed.Remove => Without(CommentGone.Removed),
            _ => all
        };

        CommentItem[] Change(Func<CommentItem, CommentItem> change) => all.Select(comment => comment.Id == act.To!.Id ? change(comment) : comment with { Answers = comment.Answers.Select(answer => answer.Id == act.To!.Id ? change(answer) : answer).ToArray() }).ToArray();

        CommentItem[] Without(CommentGone gone) => Change(comment => comment with { Gone = gone })
            .Select(comment => comment with { Answers = comment.Answers.Where(answer => answer.Gone == CommentGone.StillThere).ToArray() })
            .Where(comment => comment.Gone == CommentGone.StillThere || comment.Answers.Count > 0).ToArray();
    }

    private static CommentItem InTongue(CommentItem comment, string? language)
    {
        if (language is null or "en") return comment;
        if (comment.Original is { } original) return comment with { Words = original.Words, Original = null, IsQueued = language != original.Tag };
        return comment.Id == SampleComments.TheBracketRun.Id
            ? comment with { Words = SampleComments.Words(OfTheBracketRun[language]), Original = new CommentOriginal(comment.Words, "English") { Tag = "en" } }
            : comment with { IsQueued = !comment.IsNote };
    }
}
