# UX guidelines

The design rules, and why. The game's words are in [DOMAIN.md](DOMAIN.md), and what one page does is in its spec. This page
changes only when the owner has approved the words.

## 1. Themes

- **Dark only,** like the arcade and the games.
- **One palette per mix,** in `MixThemes`, taken from the game's own art. It makes both the MudBlazor theme and the CSS
  variables, so the two can't drift apart.
- **Two kinds of color.** Brand colors (`--mix-*`) change with the mix. Colors that mean something (`--rarity-*`,
  `--diff-*`, `--plate-*`, `--judg-*` and the rest) never change what they mean, even where the shade does.
- **A new color** goes in a mix's palette if it's brand. If it means something, it gets a group of its own and a
  `ThemeScales` accessor. If it's neither, question it.
- **Nobody looks a color up.** C# asks `ThemeScales`, and markup reads `var(--...)`.

## 2. Colors that mean something

The game's own language: **red is danger, blue is elite, and achievement climbs bronze, silver, gold, blue.**

- **Rarity** is where you stand among others: grey, silver, green, gold, ice blue, then nearly white. Never red, because a
  low place is common, not a failure.
- **Color a place by its share of the field, and print the place:** "#6 of 94 peers". It can't be read backwards. A stored
  percentile can: 1.0 is first place, and so is "top 1%".
- **Difficulty** goes from green to red. Red belongs here because rarity refuses it.
- **A chart that changed between mixes:** warm is harder, cool is easier, with an arrow and a number. Never red and green,
  which already mean something else.
- **In or out is one color, not a scale:** Hardmode's red, and the mint of the charts most players hold.
- **A card's border makes one claim, about the viewer's own record.** To Do comes first, dashed, because the player put it
  there. Then solid gold: this one counts in your top 50. Then solid green for passed, dashed green for passed on another
  mix, and dotted grey for played and not passed. A card showing someone else's score has no border.
- **A player's own score goes through `PeerScore`,** in the colors and against the peers they picked. Glow marks a line
  that was crossed, not how good a score is. A tap explains the score, never a hover, because a phone has none.

## 3. Screen sizes

Think in four classes, not in devices.

| Class | Width | What's in it |
|---|---|---|
| Desktop | 900 and up | Laptops, and tablets on their side |
| Tablet | 700 to 900 | An unfolded phone like the Galaxy Z Fold7, and tablets held upright |
| Fold | 500 to 700 | Older, narrower folds held open |
| Phone | Under 500 | Phones, and a fold's outside screen |

Below 960 the bottom menu takes over. Use these numbers. A page doesn't invent its own.

- **A scrollbar takes up to 15 pixels,** so a limit set at a device's exact width flips from one computer to the next.
  Leave a margin.
- **A phone on its side** is wide and short. Key on height (`max-height: 520px`): a width rule stacks things just where
  height is what's missing.
- **A fold changes size in the middle of a visit.** Whatever has to follow it is CSS, never Razor.
- **An overlay has to fit the narrowest phone,** 390 wide. Measure it after its slide-in has finished, not during.
- **A board drops a column before it stacks figures.** When a row still runs out of room, show the grade's art in place of
  the score.
- **A page that opens on plain markup** gives its first element 16 pixels above, or it touches the menu.

## 4. The rules

**1. The answer is above the fold.** A page has one job, and its answer shows without scrolling on a phone (390 by 844).
Filters, explanations and history come after it.

**2. Show it, don't say it.** Players know a song by its art before its name. Use the game's language first: jackets, red
Single and green Double bubbles, grade art, plate metals. A number that can be a bar or a color is one, with the number
still there.

**3. One concept, one component.** `DifficultyBubble`, `LetterGradeIcon`, `ScoreBreakdown`, `PeerScore` and `UserLabel`;
`TierSection` for a named band of charts, `LevelSpreadChart` for a spread by level, `LeaderboardDialog` for a chart's
board, and `ApexChartTheming.BaseOptions` under every graph. A new concept is a new shared component, never a restyle on
one page. A component survives a narrow space by itself: the caller only sets the limit.

**4. No color literals** in `Pages/`, `Components/` or `Shared/` (`UiColorTokenTests`). The recaps are the one exception:
they have colors of their own.

**5. Three densities:** Comfortable (cards), Compact (jackets) and Table (rows), saved per page as `Density__<Page>`,
because people use different ones for different tasks. Never a fourth. A list inside another page picks one and offers no
choice. On a phone, Comfortable is two cards across and Compact is three.

**6. Filters are furniture.** Their button and chips sit right above the list, the panel is a drawer, and on a phone they're
in the bottom bar. They never push the answer down. What sticks to the top is only what changes the data itself.

**7. Leave room for 40% more text.** Portuguese and French run long. No fixed width on a label, and nothing is cut short
without a tooltip that holds all of it. Which words stay English is in [LOCALIZATION.md](LOCALIZATION.md).

**8. Color never speaks alone.** Beside every color is a second signal: a place, a letter, an icon, a number.

**9. Loading looks like what's coming.** A skeleton has the shape of the content. Never a lone spinner on a page of data,
and a refresh keeps the old content on screen until the new is there. An empty state says what fills it: "Import your
scores to light this up". A wait that can't be shortened gets a `PatienceCard`, which fills the whole region and says what's
being worked out.

**10. Thumbs first on a phone.** What people press most is in the bottom third: the bottom menu, and `PageDock` for a page's
own actions. The top corners say who and where you are.

**11. A destructive form starts switched off, and its button names the damage.** The form is there to read but does nothing
until the person opts in. Never hide it: hiding makes people hunt. The button says "Delete my Phoenix scores", not
"Confirm". What gets worked out again because of it is said in words, not offered as a checkbox.

**12. A control under a finger never waits for the server.** While it's being dragged the browser owns its position, and the
server hears only the release. Otherwise the thumb is pulled backwards, on the real site and never on localhost.
`RangeSlider` is the one to copy. A text box has the same problem one key at a time, so it binds with `@bind`
(`LiveValueWriteBackTests`).

**13. A page meant to be found and quoted is real HTML.** Everything a reader could cite is in the page as it arrives. What
moves on it is one small script with no data of its own, so it can't disagree with the page. An interactive part is only for
what needs the server.

**14. A masked field tells password managers what it is,** with `PasswordManagerHints` (`PasswordFieldAutofillTests`). The
piugame login uses the same values everywhere, so one saved entry fills them all. Never put a `<form>` around it: Enter
would leave the page.

## 5. Cards and rows

- **A chart's bubble and its song's jacket, together, are how it's known, everywhere.** The jacket alone is a song, and a
  song has several charts. The bubble says which one, so it's part of the chart's identity, not a decoration.
- **Bubble, then jacket, then name,** always in that order.
- **Every bubble that stands for a chart glows, everywhere, unless the player switched the glow off.** Give the bubble its
  chart, never only a type and a level (`EveryBubbleGlowsTests`).
- **A score is the grade over the plate, with the number beside them.** It's as tall as the number, and the song's name
  keeps the width.
- **On a chart card the score sits across the jacket's bottom edge, and the name rides above it.** A printed value shares
  the score's line, or the name's when there's no score. A long name ends in "…" just before the value.
- **Hover is a ring around the card.** The border belongs to the card's state. Only the parts that open the chart light the
  ring.
- **A leaderboard is compact rows,** never a table in a card: the place and its change on the left, then the player, then
  the figures on the right. Copy the Official Leaderboards rankings. Their styles are the `.olb-*` ones in `site.css`. A
  grid of numbers that really is a table stays one.
- **A list of hundreds shows one folder at a time,** through `FolderPicker`. Folders with nothing in them are dimmed, never
  hidden.
- **The difficulty bubble has no tooltip.** A chart's facts are in its dialog, which a press opens nearly everywhere.
- **Every avatar is a circle, and a flag is paint behind the name,** never a picture in front of it.

## 6. When a mix can't answer

- **Every page opens on every mix.** One with nothing to show says so at once, with `MixUnavailableNotice`: the mix never
  had it, or it isn't built yet. Those are two different promises. Never show zeros as if someone had measured them.
- **An honest answer beats a refusal.** Where another mix's answer is the right one to show, show it.
- **Hiding a link doesn't close a page.** Someone arrives by bookmark.
- **A widget keeps its place on the dashboard** and says it on its own card.

## 7. Words and numbers

- **The site never says "we".** One person runs it. "I" where a person decides or promises, "PIU Scores" or nobody at all
  where the site does something by itself.
- **Player pages never say "webhook".** That's a tool maker's word. A player reads "this tool gets your scores when you
  import".
- **A secret is shown once,** and the page says so before making it.
- **What can't be worked out says so.** No bar at 0% for something the site can't measure.
- **PUMBILITY** has two decimals on its own pages and on the official boards, and is whole everywhere else. A gain goes
  through `PumbilityFormat.Gain`: whole from 10 up, one decimal from 1, two below, always cut and never rounded up. A
  number someone has to reach is whole. Nothing is rounded before the screen (`PumbilityPrecisionTests`).

## 8. Traps in the components

- **Making a field shorter** takes a selector five classes deep, ending in `.mud-input-slot.mud-input-root`. MudBlazor's own
  rule is three deep and wins without a word.
- **`MaxWidth.Small` limits nothing here.** Use `MaxWidth.False` and set the width in the dialog's own styles.
- **Never wrap a dialog in the flag that closes it.** `@if (_show) { <MudDialog @bind-Visible="_show" /> }` leaves the dark
  layer behind, over a page nobody can press.
- **"…" needs an element of its own.** It never draws on a flex element, and text inside a `MudTooltip` needs a flex column
  around the tooltip, or `display: block` on it.
- **A style in one page's `<style>` exists only on that page.** What two pages share goes in `site.css`.
