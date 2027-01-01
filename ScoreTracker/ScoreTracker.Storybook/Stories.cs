using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.Storybook.Pages.Boards;
using ScoreTracker.Storybook.Pages.Buttons;
using ScoreTracker.Storybook.Pages.Charts;
using ScoreTracker.Storybook.Pages.Choices;
using ScoreTracker.Storybook.Pages.Data;
using ScoreTracker.Storybook.Pages.Decks;
using ScoreTracker.Storybook.Pages.Draws;
using ScoreTracker.Storybook.Pages.Feedback;
using ScoreTracker.Storybook.Pages.Fields;
using ScoreTracker.Storybook.Pages.Filters;
using ScoreTracker.Storybook.Pages.GettingStarted;
using ScoreTracker.Storybook.Pages.Graphs;
using ScoreTracker.Storybook.Pages.Layout;
using ScoreTracker.Storybook.Pages.Levels;
using ScoreTracker.Storybook.Pages.Lights;
using ScoreTracker.Storybook.Pages.Lines;
using ScoreTracker.Storybook.Pages.Overlays;
using ScoreTracker.Storybook.Pages.Players;
using ScoreTracker.Storybook.Pages.Progress;
using ScoreTracker.Storybook.Pages.Scores;
using ScoreTracker.Storybook.Pages.Sessions;
using ScoreTracker.Storybook.Pages.Shell;
using ScoreTracker.Storybook.Pages.Status;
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
        new("ConfirmButton", "Confirm button", typeof(ConfirmButtonPage), Components, "Buttons")
        {
            Lede = "A button that asks its question right where you pressed it.",
            OtherWords = "confirm are you sure delete armed tap again message box destructive",
            Components = [typeof(ConfirmButton)],
            WorksWith = WorksWith.TheScript,
            Picture = ConfirmButtonPage.Picture,
            PictureWidth = 420
        },
        new("CopyButton", "Copy button", typeof(CopyButtonPage), Components, "Buttons")
        {
            Lede = "Copies something and shows a check where you pressed, or opens your phone’s own share menu.",
            OtherWords = "copy clipboard share link invite paste native share sheet copy and share",
            Components = [typeof(CopyButton), typeof(ShareButton)],
            WorksWith = WorksWith.TheScript,
            Picture = CopyButtonPage.Picture,
            PictureWidth = 260
        },
        new("Segmented", "Segmented", typeof(SegmentedPage), Components, "Choices")
        {
            Lede = "Two to five short answers side by side, with one of them picked.",
            OtherWords = "toggle group button switcher density comfortable compact table view mode singles doubles radio pill",
            Components = [typeof(Segmented<>), typeof(DensitySwitch)],
            Records = [typeof(Choice<>)],
            WorksWith = WorksWith.TheBrowser,
            Picture = SegmentedPage.Picture
        },
        new("Tabs", "Tabs", typeof(TabsPage), Components, "Choices")
        {
            Lede = "The names of the parts of a page, with a line under the one you are on.",
            OtherWords = "navigation section nav subpages underline panels",
            Components = [typeof(Tabs)],
            Records = [typeof(TabItem), typeof(PlayerGroups), typeof(PlayerGroup)],
            WorksWith = WorksWith.TheBrowser,
            Picture = TabsPage.Picture,
            PictureWidth = 260
        },
        new("ChoiceChips", "Choice chips", typeof(ChoiceChipsPage), Components, "Choices")
        {
            Lede = "A loose set of answers where you can pick several, or none.",
            OtherWords = "filter facets multi select toggle pills tags checkbox set",
            Components = [typeof(ChoiceChips<>)],
            Records = [typeof(Choice<>)],
            WorksWith = WorksWith.TheBrowser,
            Picture = ChoiceChipsPage.Picture
        },
        new("ChoiceCards", "Choice cards", typeof(ChoiceCardsPage), Components, "Choices")
        {
            Lede = "A question whose answers each need a sentence: big cards, pick one.",
            OtherWords = "radio group options privacy plan",
            Components = [typeof(ChoiceCards<>)],
            Records = [typeof(Choice<>)],
            WorksWith = WorksWith.TheBrowser,
            Picture = ChoiceCardsPage.Picture
        },
        new("RadioList", "Radio list", typeof(RadioListPage), Components, "Choices")
        {
            Lede = "One of a few, as plain lines with a sentence under each. A line can hold a box.",
            OtherWords = "radio group buttons options pick one number in a sentence settings",
            Components = [typeof(RadioList<>)],
            Records = [typeof(Choice<>)],
            WorksWith = WorksWith.TheScript,
            Picture = RadioListPage.Picture
        },
        new("Checkbox", "Checkbox", typeof(CheckboxPage), Components, "Choices")
        {
            WorksWith = WorksWith.TheBrowser,
            Lede = "A box to tick, for something that counts when you press Save or Delete.",
            OtherWords = "checkbox tick check agree tristate boolean form",
            Components = [typeof(Checkbox)],
            Picture = CheckboxPage.Picture
        },
        new("Switch", "Switch", typeof(SwitchPage), Components, "Choices")
        {
            Lede = "Turns one thing on or off, right away. Where a save bar waits, it waits with the rest.",
            OtherWords = "toggle setting boolean instant",
            Components = [typeof(Switch)],
            WorksWith = WorksWith.TheBrowser,
            Picture = SwitchPage.Picture
        },
        new("SettingRow", "Setting row", typeof(SettingRowPage), Components, "Choices")
        {
            Lede = "One setting on one line: its name, what it does, and its control at the end.",
            OtherWords = "settings preferences options form saved autosave account config",
            Components = [typeof(SettingRow)],
            WorksWith = WorksWith.TheConnection,
            Picture = SettingRowPage.Picture
        },
        new("Field", "Field", typeof(FieldPage), Components, "Fields")
        {
            Lede = "The frame every box to fill in shares: its name above, help and mistakes below.",
            OtherWords = "form field label helper error validation required optional wrapper",
            Components = [typeof(Field)],
            Playground = FieldPage.Playground,
            Picture = FieldPage.Picture
        },
        new("TextField", "Text field", typeof(TextFieldPage), Components, "Fields")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "A box you type words into: one line, many lines, a search or a password.",
            OtherWords = "input textbox textarea search password email url multiline comment login",
            Components = [typeof(TextField), typeof(LoginFields)],
            Records = [typeof(PiuLogin)],
            Picture = TextFieldPage.Picture
        },
        new("NumberField", "Number field", typeof(NumberFieldPage), Components, "Fields")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "A box for a number that isn’t a score.",
            OtherWords = "numeric input number stepper quantity min max spin",
            Components = [typeof(NumberField<>)],
            Playground = NumberFieldPage.Playground,
            Picture = NumberFieldPage.Picture
        },
        new("Select", "Select", typeof(SelectPage), Components, "Fields")
        {
            WorksWith = WorksWith.TheBrowser,
            Lede = "One line that opens a list to pick from.",
            OtherWords = "dropdown combo options picker native",
            Components = [typeof(Select<>)],
            Records = [typeof(Choice<>)],
            Picture = SelectPage.Picture
        },
        new("SearchPicker", "Search picker", typeof(SearchPickerPage), Components, "Fields")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "Type a few letters, get matching charts, songs or players with their pictures, press one.",
            OtherWords = "autocomplete typeahead combobox find player lookup and",
            Components = [typeof(SearchPicker<>)],
            Records = [typeof(Found<>)],
            Picture = SearchPickerPage.Picture,
            PictureWidth = 340
        },
        new("RangeSlider", "Range slider", typeof(RangeSliderPage), Components, "Fields")
        {
            WorksWith = WorksWith.TheScript,
            Lede = "A line with one or two handles, for a rough amount or a span.",
            OtherWords = "min max level bpm double handle dual",
            Components = [typeof(RangeSlider)],
            Records = [typeof(NumberSpan), typeof(FolderKind)],
            Picture = RangeSliderPage.Picture
        },
        new("DateField", "Date field", typeof(DateFieldPage), Components, "Fields")
        {
            WorksWith = WorksWith.TheBrowser,
            Lede = "Picks a day.",
            OtherWords = "picker calendar from to deadline",
            Components = [typeof(DateField)],
            Picture = DateFieldPage.Picture
        },
        new("FileDrop", "File drop", typeof(FileDropPage), Components, "Fields")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "Where you give the site a file or a photo.",
            OtherWords = "upload drag photo camera csv attachment image proof",
            Components = [typeof(FileDrop)],
            Picture = FileDropPage.Picture,
            PictureWidth = 340
        },
        new("MixPicker", "Mix picker", typeof(MixPickerPage), Components, "Fields")
        {
            WorksWith = WorksWith.TheBrowser,
            Lede = "Chooses which version of the game you mean.",
            OtherWords = "phoenix xx rise switch",
            Components = [typeof(MixPicker)],
            Picture = MixPickerPage.Picture,
            PictureWidth = 340
        },
        new("SaveBar", "Save bar", typeof(SaveBarPage), Components, "Fields")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "A bar that appears when you’ve changed something others will see, with Save and Undo changes.",
            OtherWords = "unsaved changes dirty form publish discard footer bar",
            Components = [typeof(SaveBar)],
            Picture = SaveBarPage.Picture,
            PictureWidth = 340
        },
        new("Dialog", "Dialog", typeof(DialogPage), Components, "Overlays")
        {
            Lede = "A box on top of the page for one job, which you finish or close.",
            OtherWords = "modal drawer sheet bottom sheet overlay popup window side panel message box",
            Components = [typeof(Dialog)],
            WorksWith = WorksWith.TheScript,
            Playground = DialogPage.Playground,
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
        new("Toast", "Toast", typeof(ToastPage), Components, "Feedback")
        {
            Lede = "A short message near the bottom that says something happened, often with Undo.",
            OtherWords = "snackbar notification message undo alert corner",
            Components = [typeof(Toasts)],
            WorksWith = WorksWith.TheConnection,
            Picture = ToastPage.Picture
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
            Records = [typeof(AppliedFilter)],
            Picture = EmptyStatePage.Picture
        },
        new("Gate", "Gate", typeof(GatePage), Components, "Feedback")
        {
            Lede = "What you get in place of a page you can’t see: sign in, private, gone, never in this mix, or not built for it yet.",
            OtherWords = "sign in wall login required private not found 404 dead link invite landing unavailable mix empty account",
            Components = [typeof(Gate), typeof(LandingCard)],
            Picture = GatePage.Picture
        },
        new("Loading", "Loading", typeof(LoadingPage), Components, "Feedback")
        {
            Lede = "What you see while something is on its way.",
            OtherWords = "spinner skeleton progress placeholder shimmer busy wait pad patience",
            Components = [typeof(Loading)],
            Picture = LoadingPage.Picture
        },
        new("PatienceCard", "Patience card", typeof(PatienceCardPage), Components, "Feedback")
        {
            Lede = "What stands in for a page that needs a while, and says what is happening.",
            OtherWords = "wait spinner patience pad long loading progress slow long wait",
            Components = [typeof(PatienceCard)],
            WorksWith = WorksWith.TheScript,
            Picture = PatienceCardPage.Picture,
            PictureWidth = 400
        },
        new("ReconnectCard", "Reconnect card", typeof(ReconnectCardPage), Components, "Feedback")
        {
            Lede = "The card that says the connection is gone, and that what you see is still safe to read.",
            OtherWords = "offline disconnected connection lost reload circuit retry error crash",
            Components = [typeof(ReconnectCard)],
            WorksWith = WorksWith.TheScript,
            Picture = ReconnectCardPage.Picture
        },
        new("DangerForm", "Danger form", typeof(DangerFormPage), Components, "Feedback")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "A form for deleting a lot, which stays off until you’ve said exactly what and that you mean it.",
            OtherWords = "delete account destructive danger zone type to confirm remove data",
            Components = [typeof(DangerForm)],
            Picture = DangerFormPage.Picture,
            PictureWidth = 460
        },
        new("Table", "Table", typeof(TablePage), Components, "Data")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "Rows and columns, for numbers you want to compare or sort.",
            OtherWords = "data grid columns sort header sticky simple cells matrix",
            Components = [typeof(Table<>)],
            Records = [typeof(Column<>), typeof(SortBy)],
            Playground = TablePage.Playground,
            Picture = TablePage.Picture,
            PictureWidth = 340
        },
        new("Pager", "Pager", typeof(PagerPage), Components, "Data")
        {
            WorksWith = WorksWith.TheBrowser,
            Lede = "Moves through a long list, a page at a time or by showing more.",
            OtherWords = "pagination pages next previous load more show more infinite pages and more",
            Components = [typeof(Pager)],
            Picture = PagerPage.Picture,
            PictureWidth = 330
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
        new("ListBar", "List bar", typeof(ListBarPage), Components, "Data")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "The line above a list: how many there are, what is filtered, how it’s sorted and how it’s shown.",
            OtherWords = "toolbar filter sort filters drawer applied chips clear all count facets search density",
            Components = [typeof(ListBar), typeof(FilterPanel), typeof(FilterGroup)],
            Records = [typeof(AppliedFilter), typeof(Choice<>), typeof(SortBy)],
            Picture = ListBarPage.Picture,
            PictureWidth = 430
        },
        new("CodeBlock", "Code block", typeof(CodeBlockPage), Components, "Data")
        {
            Lede = "Text for a computer, with a copy button, and secrets that show once.",
            OtherWords = "api key token secret webhook pre monospace snippet",
            Components = [typeof(CodeBlock)],
            WorksWith = WorksWith.TheScript,
            Picture = CodeBlockPage.Picture,
            PictureWidth = 440
        },
        new("QrCode", "Code to scan", typeof(QrCodePage), Components, "Data")
        {
            Lede = "An address a phone opens with its camera.",
            OtherWords = "qr code scan camera link share poster",
            Components = [typeof(QrCode)],
            Playground = QrCodePage.Playground,
            Picture = QrCodePage.Picture,
            PictureWidth = 140
        },
        new("GraphCard", "Graph card", typeof(GraphCardPage), Components, "Graphs")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "The frame around every graph: its name, the answer in one sentence, the key, and what to say when there isn’t enough to draw.",
            OtherWords = "chart graph legend tooltip axis visualization apex data table figure",
            Components = [typeof(GraphCard)],
            Records = [typeof(GraphKey)],
            Playground = GraphCardPage.Playground,
            Picture = GraphCardPage.Picture,
            PictureWidth = 420
        },
        new("LineGraph", "Line graph", typeof(LineGraphPage), Components, "Graphs")
        {
            WorksWith = WorksWith.TheScript,
            Lede = "How a number moved, over time or over levels.",
            OtherWords = "line area step trend sparkline history over time apexcharts timeline",
            Components = [typeof(LineGraph)],
            Records = [typeof(GraphLine), typeof(Axis), typeof(Written), typeof(GraphMark), typeof(GraphPoint)],
            Playground = LineGraphPage.Playground,
            Picture = LineGraphPage.Picture,
            PictureWidth = 420
        },
        new("BarGraph", "Bar graph", typeof(BarGraphPage), Components, "Graphs")
        {
            WorksWith = WorksWith.TheScript,
            Lede = "How much of each: bars beside each other or under each other.",
            OtherWords = "bars columns stacked histogram distribution breakdown parts share percentage",
            Components = [typeof(BarGraph)],
            Records = [typeof(GraphBar), typeof(GraphPart), typeof(Axis), typeof(GraphMark)],
            Playground = BarGraphPage.Playground,
            Picture = BarGraphPage.Picture,
            PictureWidth = 420
        },
        new("StatPicks", "Stat picks", typeof(StatPicksPage), Components, "Lights")
        {
            Lede = "A row of numbers to press: one of them is on, and lights up the rest of the page.",
            OtherWords = "stats metric switch toggle filter pills chips kpi tabs swipe row of stats",
            Components = [typeof(StatPicks<>)],
            Records = [typeof(Choice<>)],
            WorksWith = WorksWith.TheScript,
            Picture = StatPicksPage.Picture,
            PictureWidth = 330
        },
        new("DayBars", "Day bars", typeof(DayBarsPage), Components, "Lights")
        {
            Lede = "Four weeks as 28 bars. Drag them, press one or play them to see any of those days.",
            OtherWords = "timeline slider scrubber histogram bar chart sparkline play days weeks activity",
            Components = [typeof(DayBars)],
            Records = [typeof(DayBar)],
            WorksWith = WorksWith.TheScript,
            Picture = DayBarsPage.Picture
        },
        new("AskBar", "Ask bar", typeof(AskBarPage), Components, "Lights")
        {
            Lede = "One question at the top of a page, with the one button that answers it, and often “Not now”.",
            OtherWords = "banner prompt nudge invite onboarding dismiss call to action not now later",
            Components = [typeof(AskBar)],
            WorksWith = WorksWith.TheScript,
            Playground = AskBarPage.Playground,
            Picture = AskBarPage.Picture,
            PictureWidth = 340
        },
        new("SignInChoices", "Sign-in choices", typeof(SignInChoicesPage), Components, "Shell")
        {
            Lede = "The buttons for signing in with Discord, Google or your PIUGAME account.",
            OtherWords = "login log in oauth discord google piugame account connect ways to sign in",
            Components = [typeof(SignInChoices)],
            Picture = SignInChoicesPage.Picture
        },
        new("Dock", "Dock", typeof(DockPage), Components, "Shell")
        {
            Lede = "A bar at the foot of a phone that holds this page’s main button within reach of your thumb.",
            OtherWords = "bottom bar action bar sticky footer cta thumb page actions fab",
            Components = [typeof(Dock)],
            WorksWith = WorksWith.TheScript,
            Picture = DockPage.Picture,
            PictureWidth = 390
        },
        new("Line", "Line", typeof(LinePage), Components, "Lines")
        {
            Lede = "Who is connected to whom, and how: one line between two ends, whose shape says what it means.",
            OtherWords = "wire connection link cable dashed dotted arrow relation between edge legend",
            Components = [typeof(Line)],
            Picture = LinePage.Picture,
            PictureWidth = 260
        },
        new("LineBoard", "Line board", typeof(LineBoardPage), Components, "Lines")
        {
            Lede = "One hub, and a line from it to every row that belongs to it. A switch at a line’s end turns it off, and a finger can pull over several.",
            OtherWords = "wires hub connections permissions access toggle swipe stroke drag switches many at once connected apps",
            Components = [typeof(LineBoard), typeof(LineStart), typeof(LineEnd)],
            Records = [typeof(SwitchedLines)],
            WorksWith = WorksWith.TheConnection,
            Picture = LineBoardPage.Picture,
            PictureWidth = 390
        },
        new("LineMap", "Line map", typeof(LineMapPage), Components, "Lines")
        {
            Lede = "Three stops and the lines between them. Each line says how it stands, and leads to what’s behind it.",
            OtherWords = "wires diagram flow pipeline topology status overview route graph nodes",
            Components = [typeof(LineMap)],
            Records = [typeof(MapStop), typeof(MapLine), typeof(SmallBar)],
            WorksWith = WorksWith.TheScript,
            Picture = LineMapPage.Picture,
            PictureWidth = 330
        },
        new("FormSteps", "Form steps", typeof(FormStepsPage), Components, "Lines")
        {
            Lede = "A form drawn down a line. A mark at each step says where it stands, while you type.",
            OtherWords = "stepper wizard checklist progress vertical onboarding setup timeline done open",
            Components = [typeof(FormSteps), typeof(FormStep)],
            Picture = FormStepsPage.Picture,
            PictureWidth = 220
        },
        new("SmallBars", "Small bars", typeof(SmallBarsPage), Components, "Lines")
        {
            Lede = "What ran in the last days, a bar a day, beside the words that count it.",
            OtherWords = "sparkline spark bars mini chart activity history failures trend days",
            Components = [typeof(SmallBars)],
            Records = [typeof(SmallBar)],
            Picture = SmallBarsPage.Picture,
            PictureWidth = 300
        },
        new("PartMap", "Part map", typeof(PartMapPage), Components, "Status")
        {
            Lede = "The parts of something that runs, what hangs on what, and what a stop takes with it.",
            OtherWords = "dependency graph topology diagram health dashboard overview outage impact blast radius nodes services map",
            Components = [typeof(PartMap)],
            Records = [typeof(MapColumn), typeof(MapPart), typeof(MapNews), typeof(MapEdge), typeof(MapServer), typeof(MapGround), typeof(MapFigure), typeof(AmountBar), typeof(MapTie), typeof(MapCause)],
            WorksWith = WorksWith.TheScript,
            Picture = PartMapPage.Picture,
            PictureWidth = 720
        },
        new("DayWall", "Day wall", typeof(DayWallPage), Components, "Status")
        {
            Lede = "A month of every job: a row for each, a box for each day it ran.",
            OtherWords = "heatmap calendar uptime history cron jobs runs matrix grid status page month crashes",
            Components = [typeof(DayWall)],
            Records = [typeof(WallGroup), typeof(WallRow), typeof(WallAmounts), typeof(AmountBar)],
            Picture = DayWallPage.Picture,
            PictureWidth = 720
        },
        new("HourTracks", "Hour tracks", typeof(HourTracksPage), Components, "Status")
        {
            Lede = "Graphs of the same hours, one under the other, with what happened as marks. Press an hour to read it.",
            OtherWords = "timeline small multiples bar chart telemetry metrics events annotations restarts crashes day",
            Components = [typeof(HourTracks)],
            Records = [typeof(TrackHour), typeof(HourGraph), typeof(AmountBar), typeof(HourMarks), typeof(HourMark)],
            WorksWith = WorksWith.TheScript,
            Picture = HourTracksPage.Picture,
            PictureWidth = 500
        },
        new("WorkRun", "Work run", typeof(WorkRunPage), Components, "Status")
        {
            Lede = "Something that takes a while: a clock as long as it runs, then how it ended.",
            OtherWords = "job task progress elapsed timer stopwatch running finished crashed failed background duration",
            Components = [typeof(WorkRun)],
            WorksWith = WorksWith.TheScript,
            Picture = WorkRunPage.Picture,
            PictureWidth = 340
        },
        new("TickSteps", "Tick steps", typeof(TickStepsPage), Components, "Status")
        {
            Lede = "The steps of one piece of work, ticked off one after another, each with what it found.",
            OtherWords = "checklist pipeline stepper progress wizard stages flow done running failed",
            Components = [typeof(TickSteps)],
            Records = [typeof(TickStep)],
            Picture = TickStepsPage.Picture,
            PictureWidth = 340
        },
        new("DayLine", "Day line", typeof(DayLinePage), Components, "Status")
        {
            Lede = "A line with a bar for each of the last fourteen days. It opens on what’s behind them.",
            OtherWords = "sparkline accordion expand issue error log list row recurring fold group frequency",
            Components = [typeof(DayLine)],
            Picture = DayLinePage.Picture,
            PictureWidth = 440
        },
        new("HangsOn", "Hangs on", typeof(HangsOnPage), Components, "Status")
        {
            Lede = "One part between what it hangs on and what hangs on it.",
            OtherWords = "dependencies upstream downstream needs feeds neighbors tree relations impact",
            Components = [typeof(HangsOn)],
            Records = [typeof(Hanging)],
            Picture = HangsOnPage.Picture,
            PictureWidth = 340
        },
        new("Score", "Score", typeof(ScorePage), GameComponents, "Scores")
        {
            Lede = "What someone got on a chart: the grade, the plate and the number.",
            OtherWords = "grade plate result judgement perfect great good bad miss combo score breakdown letter",
            Components = [typeof(Score), typeof(Judgements)],
            Records = [typeof(ScoreEntry), typeof(StageEnd)],
            Playground = ScorePage.Playground,
            Picture = ScorePage.Picture,
            PictureWidth = 260
        },
        new("PlayMarks", "Play marks", typeof(PlayMarksPage), GameComponents, "Scores")
        {
            Lede = "Small marks on a play: your top 50, a first in a folder, a place on the board.",
            OtherWords = "badge emoji crown skull highlight top 50 hardmode debut attempts what a play earned",
            Components = [typeof(PlayMarks)],
            Records = [typeof(PlayMark)],
            WorksWith = WorksWith.TheScript,
            Picture = PlayMarksPage.Picture,
            PictureWidth = 190
        },
        new("OwnScore", "Own score", typeof(OwnScorePage), GameComponents, "Scores")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "Your score, in the color of how it stands among your peers, and what that means when you press it.",
            OtherWords = "peer score glow standing peers comparison color percentile rivals mine your score",
            Components = [typeof(OwnScore)],
            Records = [typeof(ScoreEntry), typeof(PeerStanding), typeof(PeerBoard), typeof(ScoreColors)],
            Playground = OwnScorePage.Playground,
            Picture = OwnScorePage.Picture
        },
        new("ScoreForm", "Score form", typeof(ScoreFormPage), GameComponents, "Scores")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "Where you type a score: the number, the result, and Save.",
            OtherWords = "record score entry submit quick record add score input plate broken number box",
            Components = [typeof(ScoreForm), typeof(ScoreField)],
            Records = [typeof(ScoreEntry)],
            Picture = ScoreFormPage.Picture,
            PictureWidth = 420
        },
        new("ScoreInPlace", "Score in place", typeof(ScoreInPlacePage), GameComponents, "Scores")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "Where your score stands you type the new one, and tap the plate you got. Nothing tapped is broken.",
            OtherWords = "record score entry submit quick record add score input plate picker broken passed letter inline no box",
            Components = [typeof(ScoreInPlace)],
            Records = [typeof(ScoreEntry)],
            Picture = ScoreInPlacePage.Picture,
            PictureWidth = 380
        },
        new("ResultCard", "Result card", typeof(ResultCardPage), GameComponents, "Scores")
        {
            Lede = "What stands where the form was, once a score is saved: the new one beside the one before, and what it brought.",
            OtherWords = "saved recorded after save gain worth pumbility goal reached next grade perfect game celebrate result screen",
            Components = [typeof(ResultCard)],
            Records = [typeof(ScoreEntry), typeof(PeerStanding), typeof(GradeGoal)],
            Picture = ResultCardPage.Picture,
            PictureWidth = 380
        },
        new("ChartLife", "Chart life", typeof(ChartLifePage), GameComponents, "Scores")
        {
            Lede = "What happened to a chart on each mix, the oldest first.",
            OtherWords = "history debut rerated removed revived level change patch version mixes timeline",
            Components = [typeof(ChartLife)],
            Records = [typeof(LifeEvent)],
            Picture = ChartLifePage.Picture,
            PictureWidth = 380
        },
        new("LevelTrail", "Level trail", typeof(LevelTrailPage), GameComponents, "Scores")
        {
            Lede = "One chart’s levels through all the mixes it was on, as a line, with yours lit in it.",
            OtherWords = "history levels line sparkline mixes rerated uprated downrated through time life step gap",
            Components = [typeof(LevelTrail)],
            Records = [typeof(TrailStop)],
            Picture = LevelTrailPage.Picture,
            PictureWidth = 260
        },
        new("SongTrails", "Song trails", typeof(SongTrailsPage), GameComponents, "Scores")
        {
            Lede = "All charts of a song through all its mixes, on one scale, with your best on each.",
            OtherWords = "song history charts levels lanes timeline mixes drawing every chart",
            Components = [typeof(SongTrails)],
            Records = [typeof(ChartTrail), typeof(TrailStop)],
            Picture = SongTrailsPage.Picture,
            PictureWidth = 420
        },
        new("GameArt", "Game art", typeof(GameArtPage), GameComponents, "Scores")
        {
            Lede = "The game’s own pictures: grades, plates, commands, flags and mix logos.",
            OtherWords = "image picture letter grade icon plate sprite logo flag badge art img",
            Components = [typeof(GameArt)],
            Picture = GameArtPage.Picture,
            PictureWidth = 260
        },
        new("Change", "Change", typeof(ChangePage), GameComponents, "Scores")
        {
            Lede = "How much something went up or down, or what it was and what it is now.",
            OtherWords = "delta difference trend arrow up down gain pumbility points value worth new harder easier rerated was now before after",
            Components = [typeof(Change)],
            Picture = ChangePage.Picture,
            PictureWidth = 240
        },
        new("ValueTag", "Value tag", typeof(ValueTagPage), GameComponents, "Scores")
        {
            Lede = "The small box that says what a score is worth.",
            OtherWords = "pumbility chip value points worth gain box badge",
            Components = [typeof(ValueTag)],
            Picture = ValueTagPage.Picture,
            PictureWidth = 260
        },
        new("PicturePick", "Picture pick", typeof(PicturePickPage), GameComponents, "Scores")
        {
            Lede = "Pick a grade, a plate or your avatar by pressing its picture.",
            OtherWords = "plate picker grade picker broken passed result lamp select picture picker avatar score colors",
            Components = [typeof(PicturePick)],
            Records = [typeof(PictureChoice)],
            WorksWith = WorksWith.TheScript,
            Picture = PicturePickPage.Picture
        },
        new("DifficultyBubble", "Difficulty bubble", typeof(DifficultyBubblePage), GameComponents, "Charts")
        {
            Lede = "The round picture that says how hard a chart is and whether it is Singles or Doubles.",
            OtherWords = "level difficulty single double coop ball bubble folder",
            Components = [typeof(DifficultyBubble)],
            Playground = DifficultyBubblePage.Playground,
            Picture = DifficultyBubblePage.Picture
        },
        new("Jacket", "Jacket", typeof(JacketPage), GameComponents, "Charts")
        {
            Lede = "A song’s picture.",
            OtherWords = "song image cover art banner thumbnail picture video youtube",
            Components = [typeof(Jacket)],
            Playground = JacketPage.Playground,
            Picture = JacketPage.Picture
        },
        new("ChartVideo", "Chart video", typeof(ChartVideoPage), GameComponents, "Charts")
        {
            WorksWith = WorksWith.TheScript,
            Lede = "A chart’s video, in the place of its picture.",
            OtherWords = "youtube watch play player movie film clip embed half side",
            Components = [typeof(ChartVideo)],
            Picture = ChartVideoPage.Picture,
            PictureWidth = 420
        },
        new("SongLine", "Song line", typeof(SongLinePage), GameComponents, "Charts")
        {
            WorksWith = WorksWith.TheScript,
            Lede = "A whole song in one line: where it’s hard, where runs end, and where its video is.",
            OtherWords = "density timeline scrub seek progress bar hardest part breaks fail histogram video time map",
            Components = [typeof(SongLine)],
            Records = [typeof(SongBar), typeof(HardestPart), typeof(RunEnd)],
            Picture = SongLinePage.Picture,
            PictureWidth = 420
        },
        new("GradeGoals", "Grade goals", typeof(GradeGoalsPage), GameComponents, "Charts")
        {
            WorksWith = WorksWith.TheScript,
            Lede = "What the next grade takes, counted in Greats, and what it brings.",
            OtherWords = "next grade aim target progress greats missing points away rival pumbility goal",
            Components = [typeof(GradeGoals)],
            Records = [typeof(GradeGoal), typeof(GreatsInstead)],
            Picture = GradeGoalsPage.Picture,
            PictureWidth = 420
        },
        new("NextChart", "Next chart", typeof(NextChartPage), GameComponents, "Charts")
        {
            WorksWith = WorksWith.TheScript,
            Lede = "The button to the chart after this one, with its picture.",
            OtherWords = "previous next back step walk through list arrow keys j k pager",
            Components = [typeof(NextChart)],
            Picture = NextChartPage.Picture
        },
        new("ChartName", "Chart name", typeof(ChartNamePage), GameComponents, "Charts")
        {
            Lede = "A chart in one line: bubble, picture and song name, and it opens the chart.",
            OtherWords = "song title link chart label inline cell name",
            Components = [typeof(ChartName)],
            Playground = ChartNamePage.Playground,
            Picture = ChartNamePage.Picture
        },
        new("ChartCard", "Chart card", typeof(ChartCardPage), GameComponents, "Charts")
        {
            Lede = "One chart as a card: its picture, its name, and what you got on it.",
            OtherWords = "card chart tier list comfortable song tile jacket score grade plate border gold",
            Components = [typeof(ChartCard)],
            Records = [typeof(ChartItem), typeof(Skill), typeof(TrailStop)],
            Playground = ChartCardPage.Playground,
            Picture = ChartCardPage.Picture
        },
        new("ChartTile", "Chart tile", typeof(ChartTilePage), GameComponents, "Charts")
        {
            Lede = "One chart as a small picture with your grade on it.",
            OtherWords = "compact tile sticker small grid thumbnail mini",
            Components = [typeof(ChartTile)],
            Records = [typeof(ChartItem)],
            Picture = ChartTilePage.Picture
        },
        new("ChartRow", "Chart row", typeof(ChartRowPage), GameComponents, "Charts")
        {
            Lede = "One chart as a line: bubble, picture, name, score, and the number that matters here.",
            OtherWords = "row table density list line compact chart session",
            Components = [typeof(ChartRow)],
            Records = [typeof(ChartItem)],
            Playground = ChartRowPage.Playground,
            Picture = ChartRowPage.Picture,
            PictureWidth = 420
        },
        new("SkillTag", "Skill tag", typeof(SkillTagPage), GameComponents, "Charts")
        {
            Lede = "A small label for what a chart asks of you: twists, brackets, stamina.",
            OtherWords = "badge skill twist bracket stamina run tech chip category badge of a chart",
            Components = [typeof(SkillTag)],
            Records = [typeof(SkillPart)],
            Picture = SkillTagPage.Picture
        },
        new("SongCard", "Song card", typeof(SongCardPage), GameComponents, "Charts")
        {
            Lede = "A song as one result: the mixes it was on, and its charts as bubbles.",
            OtherWords = "song list songs card jacket artist strip mixes bubbles length bpm catalog result",
            Components = [typeof(SongCard), typeof(SongList)],
            Records = [typeof(SongItem), typeof(ChartItem)],
            Picture = SongCardPage.Picture,
            PictureWidth = 330
        },
        new("ChartList", "Chart list", typeof(ChartListPage), GameComponents, "Charts")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "A set of charts, shown the way you like: cards, small tiles or rows.",
            OtherWords = "grid list charts density cards tiles table collection virtualize columns pick show hide",
            Components = [typeof(ChartList), typeof(ColumnPicker<>)],
            Records = [typeof(ChartItem), typeof(ChartGroup), typeof(Column<ChartItem>), typeof(SortBy)],
            Picture = ChartListPage.Picture,
            PictureWidth = 340
        },
        new("TierSection", "Tier section", typeof(TierSectionPage), GameComponents, "Charts")
        {
            WorksWith = WorksWith.TheBrowser,
            Lede = "One tier of a tier list: its name, its color, how many charts, and the charts.",
            OtherWords = "tier list group section band collapse category highest lowest",
            Components = [typeof(TierSection)],
            Picture = TierSectionPage.Picture
        },
        new("BorderLegend", "Border legend", typeof(BorderLegendPage), GameComponents, "Charts")
        {
            Lede = "What the borders around charts mean.",
            OtherWords = "legend key borders colors meaning explain dashed gold green border key",
            Components = [typeof(BorderLegend)],
            Picture = BorderLegendPage.Picture
        },
        new("FolderPicker", "Folder picker", typeof(FolderPickerPage), GameComponents, "Charts")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "Steps through levels: one back, the grid of all levels, one forward.",
            OtherWords = "level folder difficulty stepper previous next grid picker",
            Components = [typeof(FolderPicker)],
            Picture = FolderPickerPage.Picture,
            PictureWidth = 420
        },
        new("LevelMap", "Level map", typeof(LevelMapPage), GameComponents, "Levels")
        {
            Lede = "Picks several levels at once, on a bar for every folder of the mix.",
            OtherWords = "levels range span folders difficulty histogram bars distribution stroke slide multi select filter odds weights",
            Components = [typeof(LevelMap)],
            Records = [typeof(FolderCount), typeof(LevelGroup)],
            WorksWith = WorksWith.TheConnection,
            Playground = LevelMapPage.Playground,
            Picture = LevelMapPage.Picture,
            PictureWidth = 390
        },
        new("LevelSpread", "Level spread", typeof(LevelSpreadPage), GameComponents, "Levels")
        {
            Lede = "How many charts each folder has: Singles up, Doubles down.",
            OtherWords = "levels folders histogram bars distribution spectrum step artist mix charts per level",
            Components = [typeof(LevelSpread)],
            Picture = LevelSpreadPage.Picture,
            PictureWidth = 390
        },
        new("LevelSpan", "Level span", typeof(LevelSpanPage), GameComponents, "Levels")
        {
            Lede = "A set of levels in a line, as short as it can be said.",
            OtherWords = "levels range from to plus folders bubbles sentence words",
            Components = [typeof(LevelSpan)],
            Playground = LevelSpanPage.Playground,
            Picture = LevelSpanPage.Picture
        },
        new("MixBar", "Mix bar", typeof(MixBarPage), GameComponents, "Levels")
        {
            Lede = "Every mix there is as a bar: press one, slide along them, or pull a stretch.",
            OtherWords = "mixes versions timeline history slider range stretch era generation family histogram thumb scrub progress you",
            Components = [typeof(MixBar)],
            Records = [typeof(MixLook), typeof(PlayerCard)],
            WorksWith = WorksWith.TheConnection,
            Playground = MixBarPage.Playground,
            Picture = MixBarPage.Picture,
            PictureWidth = 390
        },
        new("QuickFilter", "Quick filter", typeof(QuickFilterPage), GameComponents, "Filters")
        {
            Lede = "A ready question with its answer on it: a number, a few words and the songs behind them.",
            OtherWords = "preset shortcut saved filter toggle tile jackets count new uprated downrated passed",
            Components = [typeof(QuickFilter), typeof(QuickFilters)],
            WorksWith = WorksWith.TheConnection,
            Playground = QuickFilterPage.Playground,
            Picture = QuickFilterPage.Picture,
            PictureWidth = 330
        },
        new("SearchLine", "Search line", typeof(SearchLinePage), GameComponents, "Filters")
        {
            Lede = "One sentence with a field in it: how many there are, and with what.",
            OtherWords = "search find text narrow list count sentence input name artist",
            Components = [typeof(SearchLine)],
            WorksWith = WorksWith.TheConnection,
            Playground = SearchLinePage.Playground,
            Picture = SearchLinePage.Picture,
            PictureWidth = 420
        },
        new("FilterField", "Filter field", typeof(FilterFieldPage), GameComponents, "Filters")
        {
            Lede = "A filter as text in colors, and a list that always says what fits next.",
            OtherWords = "filter query search write type autocomplete suggestions combobox conditions and or",
            Components = [typeof(FilterField)],
            Records =
            [
                typeof(FilterQuestion), typeof(FilterHelp), typeof(FilterPiece), typeof(FilterPlace), typeof(FilterText), typeof(FilterWord), typeof(FilterProblem), typeof(FilterNote), typeof(FilterMend), typeof(FilterOffers), typeof(OfferGroup), typeof(FilterOffer),
                typeof(FilterFacts), typeof(FactGroup), typeof(FilterFact), typeof(FilterInside), typeof(FilterRun)
            ],
            WorksWith = WorksWith.TheConnection,
            Playground = FilterFieldPage.Playground,
            Picture = FilterFieldPage.Picture,
            PictureWidth = 560
        },
        new("DrawnChart", "Drawn chart", typeof(DrawnChartPage), GameComponents, "Draws")
        {
            Lede = "One card of a draw: all picture, with its name on it.",
            OtherWords = "draw card deal random protect veto keep pin match tournament face down",
            Components = [typeof(DrawnChart)],
            WorksWith = WorksWith.TheConnection,
            Playground = DrawnChartPage.Playground,
            Picture = DrawnChartPage.Picture
        },
        new("PlayerName", "Player name", typeof(PlayerNamePage), GameComponents, "Players")
        {
            Lede = "A player: their picture, their flag and their name, and it goes to their page.",
            OtherWords = "user avatar name flag country rival community label person face profile link",
            Components = [typeof(PlayerName), typeof(PlayerFace)],
            Records = [typeof(PlayerCard)],
            Playground = PlayerNamePage.Playground,
            Picture = PlayerNamePage.Picture
        },
        new("CountrySign", "Country sign", typeof(CountrySignPage), GameComponents, "Players")
        {
            Lede = "Your country’s flag, small and whole after a name, and the key that says what the signs mean.",
            OtherWords = "flag country nation region sign mark legend key",
            Components = [typeof(CountrySign), typeof(SignKey)],
            Picture = CountrySignPage.Picture
        },
        new("Monogram", "Monogram", typeof(MonogramPage), GameComponents, "Players")
        {
            Lede = "The square with letters that stands for a community or a tool.",
            OtherWords = "community tool avatar letters initials square logo",
            Components = [typeof(Monogram)],
            Playground = MonogramPage.Playground,
            Picture = MonogramPage.Picture
        },
        new("PlaystyleTag", "Playstyle tag", typeof(PlaystyleTagPage), GameComponents, "Players")
        {
            Lede = "A short label for how someone plays, such as Pass Pusher.",
            OtherWords = "pass pusher refiner balanced competitive perfectionist archetype type playstyle",
            Components = [typeof(PlaystyleTag)],
            Playground = PlaystyleTagPage.Playground,
            Picture = PlaystyleTagPage.Picture
        },
        new("Comment", "Comment", typeof(CommentPage), GameComponents, "Players")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "The talk about a chart: who it’s for, a box to write in, and the comments with their answers. A note is one only you read.",
            OtherWords = "discussion thread reply post notes vote helpful report moderate translate language link text box composer rules chat",
            Components = [typeof(CommentThread), typeof(Comment), typeof(CommentBox), typeof(CommentRules)],
            Records = [typeof(CommentItem), typeof(CommentPart), typeof(CommentOriginal), typeof(Audience), typeof(CommentAct), typeof(PlayerCard), typeof(Choice<>)],
            Picture = CommentPage.Picture,
            PictureWidth = 420
        },
        new("FaceField", "Face field", typeof(FaceFieldPage), GameComponents, "Lights")
        {
            Lede = "The faces of one community: the last to play in the middle, and the further out, the longer ago.",
            OtherWords = "members avatars activity cluster bubble cloud who played presence community people streak",
            Components = [typeof(FaceField<>)],
            Records = [typeof(FieldPlayer)],
            WorksWith = WorksWith.TheScript,
            Picture = FaceFieldPage.Picture,
            PictureWidth = 390
        },
        new("LightMap", "Light map", typeof(LightMapPage), GameComponents, "Lights")
        {
            Lede = "Where everybody plays, on a night map: one light for each player, and closer on a press.",
            OtherWords = "world map globe countries regions states night lights zoom activity communities who played heat map dots",
            Components = [typeof(LightMap)],
            Records = [typeof(LightPlace), typeof(LightCommunity), typeof(LightLegend), typeof(WaitingLight)],
            WorksWith = WorksWith.TheScript,
            Picture = LightMapPage.Picture,
            PictureWidth = 390
        },
        new("LightDisc", "Light disc", typeof(LightDiscPage), GameComponents, "Lights")
        {
            Lede = "One community as a small round heap of lights.",
            OtherWords = "community icon activity dots cluster circle sparkline who played",
            Components = [typeof(LightDisc)],
            WorksWith = WorksWith.TheScript,
            Playground = LightDiscPage.Playground,
            Picture = LightDiscPage.Picture
        },
        new("Board", "Board", typeof(BoardPage), GameComponents, "Boards")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "A ranking: places, players and their numbers, with your own row always in view.",
            OtherWords = "leaderboard ranking ranks places standings scoreboard top players position",
            Components = [typeof(Board<>)],
            Records = [typeof(BoardEntry), typeof(Column<BoardEntry>), typeof(Found<BoardEntry>)],
            Picture = BoardPage.Picture,
            PictureWidth = 420
        },
        new("BoardRow", "Board row", typeof(BoardRowPage), GameComponents, "Boards")
        {
            Lede = "One line of a ranking: place, player, number.",
            OtherWords = "leaderboard row rank place player entry standing highlight me",
            Components = [typeof(BoardRow<>)],
            Records = [typeof(BoardEntry), typeof(ScoreProof), typeof(Column<BoardEntry>)],
            Playground = BoardRowPage.Playground,
            Picture = BoardRowPage.Picture,
            PictureWidth = 420
        },
        new("OpenBoard", "Open board", typeof(OpenBoardPage), GameComponents, "Boards")
        {
            Lede = "The one board that’s open: a chart’s picture lights it from above, its name leads to the chart, and what just happened stands over the rows.",
            OtherWords = "leaderboard weekly chart of the week hero ranking picture light story month",
            Components = [typeof(OpenBoard)],
            Records = [typeof(PlayerGroups), typeof(PlayerGroup), typeof(PlaceIn)],
            Picture = OpenBoardPage.Picture,
            PictureWidth = 420
        },
        new("OpenPlace", "Open place", typeof(OpenPlacePage), GameComponents, "Boards")
        {
            Lede = "A board with nobody on it is a first place that’s open.",
            OtherWords = "empty nobody yet no entries first place invitation leaderboard",
            Components = [typeof(OpenPlace)],
            Picture = OpenPlacePage.Picture,
            PictureWidth = 420
        },
        new("EarlierScores", "Earlier scores", typeof(EarlierScoresPage), GameComponents, "Boards")
        {
            Lede = "Best scores from before a board began, under it and never in it.",
            OtherWords = "older past best scores history previous personal best company",
            Components = [typeof(EarlierScores)],
            Records = [typeof(EarlierScore), typeof(PlayerGroups), typeof(PlayerGroup)],
            WorksWith = WorksWith.TheScript,
            Picture = EarlierScoresPage.Picture,
            PictureWidth = 420
        },
        new("NewsRow", "News row", typeof(NewsRowPage), GameComponents, "Boards")
        {
            Lede = "What one player did: a chart, a score, their place, and when.",
            OtherWords = "feed activity latest recent news event import passed you",
            Components = [typeof(NewsRow)],
            Records = [typeof(NewsEntry), typeof(PlayerCard), typeof(PlayerGroups), typeof(PlayerGroup)],
            Picture = NewsRowPage.Picture,
            PictureWidth = 420
        },
        new("WeekDeck", "Week deck", typeof(WeekDeckPage), GameComponents, "Decks")
        {
            Lede = "A week’s charts, one of them open: a reel of jackets under your thumb on a phone, a ladder of levels beside the board with more room.",
            OtherWords = "song select carousel reel ladder weekly charts picker slider swipe tabs levels",
            Components = [typeof(WeekDeck)],
            Records = [typeof(DeckKey), typeof(PlayerGroups), typeof(PlayerGroup)],
            WorksWith = WorksWith.TheScript,
            Picture = WeekDeckPage.Picture,
            PictureWidth = 390
        },
        new("DeckKey", "Deck key", typeof(DeckKeyPage), GameComponents, "Decks")
        {
            Lede = "One chart in a deck: its jacket, how many players, your place, and the sign of whoever you know on it.",
            OtherWords = "jacket tile song button players place sign rival",
            Records = [typeof(DeckKey), typeof(PlayerGroups), typeof(PlayerGroup)],
            WorksWith = WorksWith.TheScript,
            Picture = DeckKeyPage.Picture,
            PictureWidth = 420
        },
        new("ActivityLine", "Activity line", typeof(ActivityLinePage), GameComponents, "Decks")
        {
            Lede = "A deck as thin bars, one for each chart and as tall as its players.",
            OtherWords = "bars spark line players busy histogram scrubber thumb",
            Components = [typeof(ActivityLine)],
            Records = [typeof(DeckKey), typeof(PlayerGroups), typeof(PlayerGroup)],
            WorksWith = WorksWith.TheScript,
            Picture = ActivityLinePage.Picture,
            PictureWidth = 390
        },
        new("SwipeBoards", "Swipe boards", typeof(SwipeBoardsPage), GameComponents, "Decks")
        {
            Lede = "The boards of a deck, side by side. One is open, and the next one comes along with a swipe.",
            OtherWords = "swipe carousel table boards cards slides pages gesture flick",
            Components = [typeof(SwipeBoards)],
            Records = [typeof(DeckKey), typeof(PlayerGroups), typeof(PlayerGroup)],
            WorksWith = WorksWith.TheScript,
            Picture = SwipeBoardsPage.Picture,
            PictureWidth = 390
        },
        new("MonthDeck", "Month deck", typeof(MonthDeckPage), GameComponents, "Decks")
        {
            Lede = "The month’s boards as keys, each with your place on it and who leads.",
            OtherWords = "monthly combined singles doubles co-op tabs switch boards place leader",
            Components = [typeof(MonthDeck)],
            Records = [typeof(MonthKey), typeof(PlayerGroups), typeof(PlayerGroup)],
            WorksWith = WorksWith.TheScript,
            Picture = MonthDeckPage.Picture,
            PictureWidth = 420
        },
        new("Skyline", "Skyline", typeof(SkylinePage), GameComponents, "Sessions")
        {
            Lede = "Every chart somebody has passed as one light, in a tower for its folder, with a session’s own large and bright on top.",
            OtherWords = "history progress towers lights passes folders levels session import histogram bar chart timeline",
            Components = [typeof(Skyline)],
            Records = [typeof(SkylineStreet), typeof(FolderTower), typeof(TowerLight)],
            WorksWith = WorksWith.TheScript,
            Picture = SkylinePage.Picture,
            PictureWidth = 390
        },
        new("SessionStrip", "Session strip", typeof(SessionStripPage), GameComponents, "Sessions")
        {
            Lede = "One bar for each session, and a slider over them: pull it back, and the towers go back in time with it.",
            OtherWords = "timeline slider scrubber history bars histogram time travel sessions import",
            Components = [typeof(SessionStrip)],
            Records = [typeof(SessionBar)],
            WorksWith = WorksWith.TheScript,
            Picture = SessionStripPage.Picture
        },
        new("NightSky", "Night sky", typeof(NightSkyPage), GameComponents, "Sessions")
        {
            Lede = "One session by itself, small enough for a card: its new passes over a line, its better scores under it, folder by folder.",
            OtherWords = "session card thumbnail sparkline miniature histogram passes upscores blocks",
            Components = [typeof(NightSky)],
            Records = [typeof(NightColumn)],
            Picture = NightSkyPage.Picture,
            PictureWidth = 220
        },
        new("Climb", "Climb", typeof(ClimbPage), GameComponents, "Sessions")
        {
            Lede = "How something grew, session by session: a column for each, and what that session added at its top.",
            OtherWords = "progress history steps growth bars columns title folder pumbility way up goal milestone session",
            Components = [typeof(Climb)],
            Records = [typeof(ClimbStep), typeof(BarMark)],
            Playground = ClimbPage.Playground,
            Picture = ClimbPage.Picture
        },
        new("Tries", "Tries", typeof(TriesPage), GameComponents, "Sessions")
        {
            Lede = "Every play of a chart up to the pass, as high as each of them got into the song.",
            OtherWords = "attempts fails breaks stage break pass history try again columns session",
            Components = [typeof(Tries)],
            Records = [typeof(Try)],
            Playground = TriesPage.Playground,
            Picture = TriesPage.Picture
        },
        new("BuiltCard", "Built card", typeof(BuiltCardPage), GameComponents, "Sessions")
        {
            Lede = "One thing a session added to, with its own past as the picture. All of it is one press.",
            OtherWords = "story achievement title folder milestone card history progress what it built on session",
            Components = [typeof(BuiltCard)],
            Playground = BuiltCardPage.Playground,
            Picture = BuiltCardPage.Picture,
            PictureWidth = 390
        },
        new("SessionCard", "Session card", typeof(SessionCardPage), GameComponents, "Sessions")
        {
            Lede = "A session among the others: its day, its counts, its night and what it moved.",
            OtherWords = "history list night import plays passes upscores previous sessions",
            Components = [typeof(SessionCard)],
            Playground = SessionCardPage.Playground,
            Picture = SessionCardPage.Picture,
            PictureWidth = 390
        },
        new("ImportBar", "Import bar", typeof(ImportBarPage), GameComponents, "Sessions")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "Where an import starts, what it says while it runs, and how it ended.",
            OtherWords = "upload sync piugame progress busy status scores last import",
            Components = [typeof(ImportBar)],
            Playground = ImportBarPage.Playground,
            Picture = ImportBarPage.Picture,
            PictureWidth = 420
        },
        new("ProgressBar", "Progress bar", typeof(ProgressBarPage), GameComponents, "Progress")
        {
            Lede = "How far something is on its way to a goal.",
            OtherWords = "progress meter bar linear goal percentage budget level",
            Components = [typeof(ProgressBar)],
            Records = [typeof(BarMark)],
            Playground = ProgressBarPage.Playground,
            Picture = ProgressBarPage.Picture
        },
        new("FolderBar", "Folder bar", typeof(FolderBarPage), GameComponents, "Progress")
        {
            Lede = "One folder as a strip of color: how many charts you have at each grade.",
            OtherWords = "spectrum lamp folder progress grades distribution strip clear",
            Components = [typeof(FolderBar)],
            Picture = FolderBarPage.Picture
        },
        new("NextStep", "Next step", typeof(NextStepPage), GameComponents, "Progress")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "The next goal in reach: what it is, how far you are, and what would get you there.",
            OtherWords = "goal next milestone target title level progress suggestion recommend gauge",
            Components = [typeof(NextStep)],
            Records = [typeof(ChartItem)],
            Picture = NextStepPage.Picture
        },
        new("TitleLadder", "Title ladder", typeof(TitleLadderPage), GameComponents, "Progress")
        {
            WorksWith = WorksWith.TheConnection,
            Lede = "The steps of a title, which ones you have and which one is next.",
            OtherWords = "titles achievements rungs levels badges skill bracket expert advanced pip",
            Components = [typeof(TitleLadder)],
            Records = [typeof(TitleStep)],
            Picture = TitleLadderPage.Picture
        },
        new("TitleBadge", "Title badge", typeof(TitleBadgePage), GameComponents, "Progress")
        {
            Lede = "The picture of a title or a PUMBILITY level.",
            OtherWords = "pumbility level title picture emblem expert",
            Components = [typeof(TitleBadge)],
            Picture = TitleBadgePage.Picture
        }
    ];

    public static Story? Find(string? name)
    {
        return All.FirstOrDefault(story => Same(story.Name, name ?? "") || Same(story.Title, name) ||
                                           story.Components.Any(c => Same(Settings.NameOf(c), name)));
    }

    private static bool Same(string one, string? other)
    {
        return one.Equals(other, StringComparison.OrdinalIgnoreCase);
    }
}
