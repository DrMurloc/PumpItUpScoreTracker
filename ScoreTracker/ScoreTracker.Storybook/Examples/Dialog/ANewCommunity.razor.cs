using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Examples.Dialog;

public sealed partial class ANewCommunity
{
    private static readonly Choice<string>[] _ways =
    [
        new("Public", "Public") { Note = "Anyone can look, and join with one press." }, new("Invite required", "Invite required") { Note = "Anyone can look. Joining takes an invite link." },
        new("Private", "Private") { Note = "Only members can see it. Joining takes an invite link." }
    ];

    private string _name = "NorCal Pump";
    private string _way = "Invite required";
}
