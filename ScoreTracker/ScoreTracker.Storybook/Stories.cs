using ScoreTracker.Components;
using ScoreTracker.Storybook.Pages.Buttons;
using ScoreTracker.Storybook.Pages.Feedback;
using ScoreTracker.Storybook.Pages.GettingStarted;
using ScoreTracker.Storybook.Pages.Layout;
using ScoreTracker.Storybook.Pages.Overlays;
using ScoreTracker.Storybook.Pages.Text;

namespace ScoreTracker.Storybook;

public static class Stories
{
    public const string GettingStarted = "Getting started";
    public const string Foundations = "Foundations";
    public const string Components = "Components";
    public const string GameComponents = "Game components";
    public const string Patterns = "Patterns";

    public static readonly IReadOnlyList<Story> All =
    [
        new("", "Overview", typeof(OverviewPage), GettingStarted)
        {
            OtherWords = "home start index gallery all components"
        },
        new("Usage", "Using a component", typeof(UsagePage), GettingStarted)
        {
            Lede = "Names, parameters and the handful of words every part shares.",
            OtherWords = "razor how to parameters enum kind tone size namespace imports conventions",
            Components = [typeof(OnDemand)],
            WorksWith = WorksWith.TheConnection
        },
        new("Layout", "Layout", typeof(LayoutPage), Components, "Layout")
        {
            Lede = "How a page is laid out: one frame around it, and a handful of ways to put things next to or under each other.",
            OtherWords = "container grid stack spacer divider hidden columns gap margin breakpoints fold responsive page row split rail",
            Components = [typeof(PageFrame)],
            Classes = LayoutPage.Classes,
            Picture = LayoutPage.Picture
        },
        new("Panel", "Panel", typeof(PanelPage), Components, "Layout")
        {
            Lede = "A box that keeps related things together, with an optional heading and a line of buttons at its foot.",
            OtherWords = "card paper box surface container elevation section",
            Components = [typeof(Panel)],
            Playground = PanelPage.Playground,
            Picture = PanelPage.Picture
        },
        new("Text", "Text", typeof(TextPage), Components, "Text")
        {
            Lede = "The ten sizes and four weights every word on the site is written in.",
            OtherWords = "typography typo font heading caption overline body size weight eyebrow muted truncate ellipsis numbers",
            Classes = TextPage.Classes,
            Picture = TextPage.Picture
        },
        new("TextLink", "Link", typeof(TextLinkPage), Components, "Text")
        {
            Lede = "Words that take you somewhere.",
            OtherWords = "anchor href external new tab back arrow text button",
            Components = [typeof(TextLink)],
            Picture = TextLinkPage.Picture
        },
        new("Icon", "Icon", typeof(IconPage), Components, "Text")
        {
            Lede = "The small pictures used beside words and on buttons, from one checked list.",
            OtherWords = "icons svg material glyph symbols picture pictogram",
            Components = [typeof(Icon)],
            Picture = IconPage.Picture
        },
        new("HelpTip", "Help tip", typeof(HelpTipPage), Components, "Text")
        {
            Lede = "A small “?” you press to read what a word or a number means.",
            OtherWords = "tooltip info question mark explain glossary hint title popover term",
            Components = [typeof(HelpTip)],
            WorksWith = WorksWith.TheBrowser,
            Picture = HelpTipPage.Picture
        },
        new("Button", "Button", typeof(ButtonPage), Components, "Buttons")
        {
            Lede = "What you press to make something happen.",
            OtherWords = "press primary secondary text outlined filled cta action loading spinner danger submit",
            Components = [typeof(Button), typeof(Actions)],
            Playground = ButtonPage.Playground,
            Picture = ButtonPage.Picture,
            PictureWidth = 260
        },
        new("IconButton", "Icon button", typeof(IconButtonPage), Components, "Buttons")
        {
            Lede = "A button with only a picture on it, for things everyone knows: close, copy, download, bookmark.",
            OtherWords = "toggle close bookmark favorite tooltip aria-label pressed",
            Components = [typeof(IconButton)],
            Playground = IconButtonPage.Playground,
            Picture = IconButtonPage.Picture,
            PictureWidth = 220
        },
        new("Dialog", "Dialog", typeof(DialogPage), Components, "Overlays")
        {
            Lede = "A box on top of the page for one job, which you finish or close.",
            OtherWords = "modal drawer sheet bottom sheet overlay popup window side panel message box",
            Components = [typeof(Dialog)],
            WorksWith = WorksWith.TheScript,
            Picture = DialogPage.Picture
        },
        new("Popover", "Popover", typeof(PopoverPage), Components, "Overlays")
        {
            Lede = "A small box that opens beside what you pressed, with a little more about it.",
            OtherWords = "flyout floating panel anchor bubble click away",
            Components = [typeof(Popover)],
            WorksWith = WorksWith.TheScript,
            Picture = PopoverPage.Picture
        },
        new("Menu", "Menu", typeof(MenuPage), Components, "Overlays")
        {
            Lede = "A short list of things to do, behind one button.",
            OtherWords = "dropdown context actions more kebab overflow sort",
            Components = [typeof(Menu), typeof(MenuItem), typeof(MenuGroup)],
            WorksWith = WorksWith.TheScript,
            Picture = MenuPage.Picture,
            PictureWidth = 240
        },
        new("Loading", "Loading", typeof(LoadingPage), Components, "Feedback")
        {
            Lede = "What you see while something is on its way.",
            OtherWords = "spinner skeleton progress placeholder shimmer busy wait pad patience",
            Components = [typeof(Loading)],
            Picture = LoadingPage.Picture
        }
    ];

    public static Story? Find(string? name)
    {
        return All.FirstOrDefault(story => Same(story.Name, name ?? "") || Same(story.Title, name) ||
                                           story.Components.Any(c => Same(c.Name, name)));
    }

    private static bool Same(string one, string? other)
    {
        return one.Equals(other, StringComparison.OrdinalIgnoreCase);
    }
}
