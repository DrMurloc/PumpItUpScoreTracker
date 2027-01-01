using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.HostedServices;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public sealed record AdminPart(string Id, string Name, IconName Icon, string Holds)
{
    public IReadOnlyList<AdminJob> Jobs { get; init; } = [];

    public IReadOnlyList<AdminButton> OneLastPress { get; init; } = [];

    public IReadOnlyList<AdminButton> Buttons { get; init; } = [];

    public AdminButton? NewPatch { get; init; }

    public AdminButton? BringIn { get; init; }

    public AdminButton? StepFiles { get; init; }

    public AdminButton? WorkOut { get; init; }

    public IReadOnlyList<PageBehind> Pages { get; init; } = [];

    public string Href => $"/Admin/{Id}";

    public string HrefOf(AdminButton button, MixEnum? mix = null) => $"{Href}?do={button.Id}{(mix == null ? "" : $"&mix={mix}")}";

    public IEnumerable<AdminButton> Presses => OneLastPress.Concat(Buttons).Concat(new[] { NewPatch, BringIn, StepFiles, WorkOut }.OfType<AdminButton>());

    public IEnumerable<string> RunNames => Jobs.Select(job => job.Id).Concat(Presses.SelectMany(button => button.RunNames));
}

public sealed record PageBehind(string Name, string Href, string What);

public sealed record WorkFacts(string? Takes = null, string? Posts = null, bool CostsMoney = false, string? Undo = null, string? Again = null);

public sealed record AdminJob(string Id, string Name, string What, string Cron, Func<RecurringJobRunner, Task> Run)
{
    public WorkFacts? Facts { get; init; }

    public string? Asks { get; init; }

    public string WhenItCrashes { get; init; } = "What it makes stays as it was until a run works.";

    public IReadOnlyList<string> OldNames { get; init; } = [];

    public Schedule Schedule { get; } = Schedule.Of(Cron);

    public (string Run, object Message) Press => (Id, new RunJobNowCommand(Id));

    public string? Question => Asks == null ? null : $"ask-{Id}";
}

public sealed record AdminButton(string Id, string Name, string OldName, string What, string? When, WorkFacts Facts)
{
    public string? Opens { get; init; }

    public ButtonForm? Form { get; init; }

    public string Word { get; init; } = "Open";

    public IReadOnlyList<MixEnum> Mixes { get; init; } = [];

    public bool IsNamedAfterItsMix { get; init; }

    public (string Run, string Name)? OnEachMix { get; init; }

    public bool IsDangerous { get; init; }

    public Func<MixEnum, object>? Sends { get; init; }

    public string? Asks { get; init; }

    public string? Question => Asks == null ? null : $"ask-{Id}";

    public IEnumerable<string> RunNames => IsNamedAfterItsMix ? Mixes.Select(NameOfItsRun) : OnEachMix != null ? Mixes.Select(NameOfItsRun).Append(OldName) : [OldName];

    public string NameOfItsRun(MixEnum mix) => IsNamedAfterItsMix ? string.Format(OldName, mix.GetName()) : OnEachMix is { } each ? string.Format(each.Run, mix.GetName()) : OldName;

    public string NameOn(MixEnum mix) => IsNamedAfterItsMix ? NameOfItsRun(mix) : OnEachMix is { } each ? string.Format(each.Name, mix.GetName()) : Name;

    public string WordOn(MixEnum mix) => IsNamedAfterItsMix ? $"{Word} {mix.GetName()}" : Word;
}

public enum ButtonForm
{
    ChartVideo,
    PlayerLock
}

public sealed record GoneButton(string Name, string Why, string PartId);
