using System.Text.RegularExpressions;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Examples.Icon;

internal sealed record IconUse(IconName Name, string For, string Words = "", string Instead = "")
{
    private const int TooShortToStandInside = 3;

    public string? Under(string[] sought)
    {
        if (Fits(sought, $"{Name} {For} {Words}")) return For;
        var was = Instead.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(old => Fits(sought, old)).ToArray();
        return was.Length == 0 ? null : $"Was {string.Join(", ", was)}";
    }

    private static bool Fits(string[] sought, string text)
    {
        var all = $" {text} {Regex.Replace(text, "([a-z0-9])([A-Z])", "$1 $2", RegexOptions.None, TimeSpan.FromSeconds(1))} ";
        return sought.All(word => all.Contains(word.Length < TooShortToStandInside ? $" {word}" : word, StringComparison.OrdinalIgnoreCase));
    }
}

internal static class IconList
{
    public static readonly IReadOnlyList<(string Title, IReadOnlyList<IconUse> Icons)> Groups =
    [
        ("Do something",
        [
            new(IconName.Add, "A score, or one more in a list", "new plus record", "AddCircleOutline PlaylistAdd"),
            new(IconName.Less, "One fewer", "minus"),
            new(IconName.Edit, "Change what’s there", "pencil write", "EditNote"),
            new(IconName.Save, "Keep what you changed", "disk", "SaveAlt"),
            new(IconName.Copy, "A link, a key, an ID", "clipboard"),
            new(IconName.Share, "Send a page or a picture"),
            new(IconName.Download, "Take it with you as a file", "export csv", "FileDownload Output"),
            new(IconName.Upload, "Import scores, send a file", "import", "UploadFile CloudDownload ImportExport Input"),
            new(IconName.Delete, "Gone for good", "bin trash remove", "DeleteForever DeleteSweep"),
            new(IconName.Undo, "Put it back"),
            new(IconName.Search, "Find a chart or a player", "find"),
            new(IconName.Filter, "Show fewer", "narrow"),
            new(IconName.Sort, "Another order", "order", "SwapVert"),
            new(IconName.Settings, "How this part is set up", "options gear cog", "Settings"),
            new(IconName.Shuffle, "Draw again", "random reroll"),
            new(IconName.Refresh, "Load it again, tries it took", "retry reload"),
            new(IconName.Restart, "Start over", "reset", "ChangeCircle"),
            new(IconName.Swap, "Trade the two sides", "reverse"),
            new(IconName.Photo, "Add a picture", "image camera", "AddAphoto"),
            new(IconName.Link, "An address to send", "url invite"),
            new(IconName.Unlink, "Take it apart again", "disconnect"),
            new(IconName.Protect, "Safe from a veto, moderating", "guard"),
            new(IconName.Veto, "Vetoed, or not in this mix", "ban no", "DoNotDisturb")
        ]),
        ("Find your way",
        [
            new(IconName.Back, "The page before", "left"),
            new(IconName.On, "All of it", "right see all"),
            new(IconName.Previous, "One back", "left"),
            new(IconName.Next, "One on, a row that opens", "right"),
            new(IconName.Expand, "Shows what’s folded", "down open", "ArrowDropDown"),
            new(IconName.Collapse, "Folds it again", "up"),
            new(IconName.Close, "Closes it, clears a box", "x clear", "Cancel"),
            new(IconName.More, "What else you can do", "dots menu", "MoreVert"),
            new(IconName.NewTab, "Leaves the site", "external"),
            new(IconName.Up, "Smallest first", "ascending"),
            new(IconName.Down, "Largest first", "descending"),
            new(IconName.Drag, "Take hold and move it", "reorder"),
            new(IconName.Size, "How big a widget is", "resize"),
            new(IconName.FullScreen, "For a screen on a wall", "projector"),
            new(IconName.ExitFullScreen, "Back to the page", "projector")
        ]),
        ("The site’s pages",
        [
            new(IconName.Home, "Your home page", "dashboard"),
            new(IconName.Charts, "Every chart", "songs", "List"),
            new(IconName.TierLists, "How hard a folder’s charts are", "folder"),
            new(IconName.WeeklyCharts, "The week’s boards"),
            new(IconName.Pumbility, "Your top 50, and what counts", "rating"),
            new(IconName.Titles, "Those you have, those to get", "medal", "Grade"),
            new(IconName.Sessions, "What you played, an older mix", "past"),
            new(IconName.Recap, "Your year, looked back on", "sparkle year", "LocalFireDepartment"),
            new(IconName.Rankings, "The top of the official boards", "podium"),
            new(IconName.Players, "Look someone up", "people"),
            new(IconName.Rivals, "Those you follow", "flame fire"),
            new(IconName.Communities, "Players who belong together", "people", "Groups"),
            new(IconName.ThisWeek, "What’s new on the boards", "daily step calendar"),
            new(IconName.Popularity, "What gets played, what it rates", "trend gain"),
            new(IconName.WhatItTakes, "What a place takes"),
            new(IconName.MixChanges, "What changed between mixes", "difference"),
            new(IconName.Compete, "A full board, a winner", "trophy cup prize"),
            new(IconName.MarchOfMurlocs, "A season and its sessions", "clock mom"),
            new(IconName.Event, "A tournament, a date", "calendar", "Event"),
            new(IconName.Randomizer, "Draw charts", "dice"),
            new(IconName.Calculator, "What a score is worth"),
            new(IconName.LifeBar, "The life bar: its calculator, and a run it ended"),
            new(IconName.Tools, "All the calculators", "wrench"),
            new(IconName.CommunityTools, "Tools other players made", "puzzle plugin"),
            new(IconName.Rules, "How it works", "book help"),
            new(IconName.Account, "Your account", "profile me", "Person Face ManageAccounts NoAccounts"),
            new(IconName.Visitor, "Somebody who isn’t signed in", "you guest nobody"),
            new(IconName.SignIn, "Into your account", "log in"),
            new(IconName.SignOut, "Out of your account", "log out"),
            new(IconName.Privacy, "The privacy policy")
        ]),
        ("On a chart and a play",
        [
            new(IconName.ToDo, "On your To Do list", "save later"),
            new(IconName.Favorite, "One you love", "heart like"),
            new(IconName.Top50, "In your top 50", "crown pumbility"),
            new(IconName.Hardmode, "In your Hardmode fifty", "skull lightning"),
            new(IconName.First, "Among your first in a folder", "new debut"),
            new(IconName.Folder, "A folder, one nearly done"),
            new(IconName.OfficialPlace, "Estimated official place", "globe world"),
            new(IconName.Graph, "How everyone scored", "stats", "ShowChart QueryStats Timeline"),
            new(IconName.Watch, "The video", "youtube play", "Videocam"),
            new(IconName.WalkedOff, "A run somebody walked off", "walk leave"),
            new(IconName.StagePass, "A run a Stage Pass ended", "square"),
            new(IconName.Music, "A song without its picture", "song"),
            new(IconName.Helpful, "A comment that helped", "thumb like"),
            new(IconName.Suggest, "Charts picked for you", "idea tips recommend", "TipsAndUpdates"),
            new(IconName.Progress, "Your progress, a level gained")
        ]),
        ("How it is",
        [
            new(IconName.Done, "Saved, picked", "tick"),
            new(IconName.Good, "It worked", "success"),
            new(IconName.NotYet, "A step still to do", "todo circle"),
            new(IconName.Careful, "Look before you go on", "caution", "WarningAmber"),
            new(IconName.Wrong, "It didn’t work", "failed"),
            new(IconName.Info, "More about it", "help question about", "Info HelpOutline"),
            new(IconName.Private, "Only you can see it, kept safe", "locked"),
            new(IconName.Visible, "Hidden, or shown", "eye"),
            new(IconName.Pin, "Stays on top"),
            new(IconName.Official, "A name from the official boards"),
            new(IconName.Live, "Happening now", "broadcast"),
            new(IconName.Timer, "Rest between charts", "clock"),
            new(IconName.Waiting, "Hasn’t started yet"),
            new(IconName.Paused, "The page went to sleep"),
            new(IconName.Offline, "No connection"),
            new(IconName.ThisDevice, "Kept on this device only", "phone"),
            new(IconName.NotBuilt, "Not built yet", "soon")
        ]),
        ("How a list looks",
        [
            new(IconName.Comfortable, "Cards with room", "density", "ViewModule"),
            new(IconName.Compact, "Small tiles", "density", "GridOn"),
            new(IconName.Table, "One row each", "density", "ViewList ViewAgenda")
        ]),
        ("Other people’s marks",
        [
            new(IconName.Discord, "Sign in, the server, the bot", "chat"),
            new(IconName.Google, "Sign in"),
            new(IconName.Facebook, "Sign in"),
            new(IconName.GitHub, "Where the site’s code is", "source"),
            new(IconName.Game, "Your PIUGAME account", "piugame")
        ]),
        ("For makers and admins",
        [
            new(IconName.Code, "The API, a widget’s schema", "developers", "Schema"),
            new(IconName.Key, "An API key", "token password", "GeneratingTokens Storage"),
            new(IconName.Bot, "The Discord bot", "robot"),
            new(IconName.Review, "Waiting to be checked", "approve", "Checklist"),
            new(IconName.Admin, "Only admins see it"),
            new(IconName.Server, "A server, a database", "storage host"),
            new(IconName.Translate, "Translations", "language"),
            new(IconName.Merge, "Two accounts into one", "join"),
            new(IconName.Sent, "Something that was sent", "delivered webhook out"),
            new(IconName.Try, "Try it once", "test run play"),
            new(IconName.Tells, "It posts something", "bell notify announce"),
            new(IconName.TellsNobody, "It tells nobody", "bell quiet silent"),
            new(IconName.Costs, "It costs money", "token price")
        ])
    ];
}
