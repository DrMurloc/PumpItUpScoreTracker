using System.Text;

namespace ScoreTracker.Components;

[Says("What’s printed of it leaves the password out.")]
public sealed record PiuLogin(
    [property: Says("The name, as typed.")] string Username = "",
    [property: Says("The password, as typed. Empty it and its box is empty too. Any other password you hand over isn’t written into the page.")] string Password = "",
    [property: Says("Whether to remember them.")] bool Remember = false)
{
    private bool PrintMembers(StringBuilder text)
    {
        text.Append($"Username = {Username}, Remember = {Remember}");
        return true;
    }
}
