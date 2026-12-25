using ScoreTracker.Components;
using ScoreTracker.Storybook.Pages.Buttons;
using ScoreTracker.Storybook.Pages.Data;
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
        new("Fold", "Fold", typeof(FoldPage), Components, "Layout")
        {
            Lede = "A heading you press to show or hide what is under it.",
            OtherWords = "accordion expansion collapse details summary disclosure chevron expand",
            Components = [typeof(Fold)],
            WorksWith = WorksWith.TheBrowser,
            Picture = FoldPage.Picture
        },
        new("Text", "Text", typeof(TextPage), Components, "Text")
        {
            Lede = "The ten sizes and four weights every word on the site is written in.",
            OtherWords = "typography typo font heading caption overline body size weight eyebrow muted truncate ellipsis numbers",
            Classes = TextPage.Classes,
            Picture = TextPage.Picture
        },
        new("PageHead", "Page head", typeof(PageHeadPage), Components, "Text")
        {
            Lede = "The top of a page: where you are, its name or its number, one line about it, and the one or two things you can do.",
            OtherWords = "title header h1 breadcrumbs back hero page name subtitle",
            Components = [typeof(PageHead)],
            Records = [typeof(Crumb)],
            Playground = PageHeadPage.Playground,
            Picture = PageHeadPage.Picture,
            PictureWidth = 420
        },
        new("SectionHead", "Section head", typeof(SectionHeadPage), Components, "Text")
        {
            Lede = "The heading of one part of a page, with a count, a “?” and one small action.",
            OtherWords = "heading h2 h3 subtitle section title count see all",
            Components = [typeof(SectionHead)],
            Playground = SectionHeadPage.Playground,
            Picture = SectionHeadPage.Picture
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
        new("Time", "Time", typeof(TimePage), Components, "Text")
        {
            Lede = "A moment, written the way you write it and in your own time zone.",
            OtherWords = "date datetime relative ago countdown deadline timezone clock last updated days left",
            Components = [typeof(Time)],
            WorksWith = WorksWith.TheScript,
            Picture = TimePage.Picture,
            PictureWidth = 260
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
        new("Notice", "Notice", typeof(NoticePage), Components, "Feedback")
        {
            Lede = "A message that’s on the page: something to know, or something to do before you go on.",
            OtherWords = "alert banner callout message warning info error success pointer",
            Components = [typeof(Notice)],
            Picture = NoticePage.Picture
        },
        new("EmptyState", "Empty state", typeof(EmptyStatePage), Components, "Feedback")
        {
            Lede = "What a list says when there is nothing in it, and what to do about it.",
            OtherWords = "no results blank zero placeholder nothing found nothing here",
            Components = [typeof(EmptyState)],
            Picture = EmptyStatePage.Picture
        },
        new("Loading", "Loading", typeof(LoadingPage), Components, "Feedback")
        {
            Lede = "What you see while something is on its way.",
            OtherWords = "spinner skeleton progress placeholder shimmer busy wait pad patience",
            Components = [typeof(Loading)],
            Picture = LoadingPage.Picture
        },
        new("ListRow", "List row", typeof(ListRowPage), Components, "Data")
        {
            Lede = "One thing in a list, with a picture, a name, a line about it and what you can do with it.",
            OtherWords = "item entry member person job avatar actions",
            Components = [typeof(ListRow)],
            Picture = ListRowPage.Picture
        },
        new("FactRows", "Fact rows", typeof(FactRowsPage), Components, "Data")
        {
            Lede = "Names and their values, one pair to a line.",
            OtherWords = "definition list key value label details properties metadata facts",
            Components = [typeof(FactRows)],
            Records = [typeof(Fact)],
            Picture = FactRowsPage.Picture
        },
        new("StatTiles", "Stat tiles", typeof(StatTilesPage), Components, "Data")
        {
            Lede = "A few numbers in a line, each with its name above it.",
            OtherWords = "stats kpi metrics numbers figures dashboard summary",
            Components = [typeof(StatTiles)],
            Records = [typeof(StatItem)],
            Playground = StatTilesPage.Playground,
            Picture = StatTilesPage.Picture,
            PictureWidth = 420
        },
        new("HeroNumber", "Hero number", typeof(HeroNumberPage), Components, "Data")
        {
            Lede = "The one big number a page is about.",
            OtherWords = "total figure headline pumbility standing rank display",
            Components = [typeof(HeroNumber)],
            Playground = HeroNumberPage.Playground,
            Picture = HeroNumberPage.Picture
        },
        new("Tag", "Tag", typeof(TagPage), Components, "Data")
        {
            Lede = "A word or two in a small box that tells you what something is.",
            OtherWords = "chip badge label status pill live marker state new",
            Components = [typeof(Tag)],
            Playground = TagPage.Playground,
            Picture = TagPage.Picture,
            PictureWidth = 280
        },
        new("CodeBlock", "Code block", typeof(CodeBlockPage), Components, "Data")
        {
            Lede = "Text for a computer, with a copy button, and secrets that show once.",
            OtherWords = "api key token secret webhook pre monospace snippet",
            Components = [typeof(CodeBlock)],
            WorksWith = WorksWith.TheScript,
            Picture = CodeBlockPage.Picture,
            PictureWidth = 440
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
