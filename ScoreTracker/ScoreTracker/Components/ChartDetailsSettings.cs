using Microsoft.AspNetCore.Components;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Components;

public abstract class ChartDetailsSettings : ComponentBase
{
    protected const string TabSettingKey = "ChartDetails__Tab";

    [Parameter] public Chart? Chart { get; set; }

    [Parameter] public bool Visible { get; set; }

    [Parameter] public EventCallback<bool> VisibleChanged { get; set; }

    [Parameter] public MixEnum Mix { get; set; } = MixEnum.Phoenix;

    [Parameter] public ChartLeaderboardScopes.LeaderboardScope BoardScope { get; set; } =
        ChartLeaderboardScopes.LeaderboardScope.World;

    [Parameter] public Name? BoardCommunity { get; set; }

    [Parameter] public bool BoardSupplemented { get; set; }

    [Parameter] public Guid? BoardSubject { get; set; }

    [Parameter] public bool AutoPlay { get; set; }

    [Parameter] public RecordedPhoenixScore? Score { get; set; }

    [Parameter] public PeerStanding? Standing { get; set; }

    [Parameter] public bool IsToDo { get; set; }

    [Parameter] public EventCallback<Guid> OnToDo { get; set; }

    [Parameter] public EventCallback OnScoreRecorded { get; set; }

    [Parameter] public Func<IEnumerable<ChartInList>>? List { get; set; }

    [Parameter] public EventCallback<ChartScored> OnScored { get; set; }

    [Parameter] public EventCallback<ChartListed> OnListed { get; set; }

    [Parameter] public int? OfficialPlace { get; set; }

    [Parameter] public int? OfficialFolderPlace { get; set; }

    [Parameter] public bool IsOnTheSongsPage { get; set; }

    [Parameter] public ChartDetailsDialog.DetailsTab? InitialTab { get; set; }

    [Parameter] public Guid? FocusCommentId { get; set; }

    [Parameter] public CommentAudience? InitialCommentAudience { get; set; }
}
