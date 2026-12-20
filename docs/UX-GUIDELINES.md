# UX Guidelines

The design philosophy and the rules that realize it — the UI sibling of [ARCHITECTURE.md](ARCHITECTURE.md). Same deal as there: philosophy first, then rules; the machine-enforceable subset is ratcheted by architecture tests and mirrored in [CLAUDE.md](../CLAUDE.md). Domain terms (Mix, Chart, Phoenix score, plate, judgment) are defined in [DOMAIN.md](DOMAIN.md).

Everything here was decided in the 2026-07 theme & shell workshop, calibrated against in-game and official-site captures of XX, Phoenix, and Phoenix 2.

---

## 1. The theme system

### One palette per mix, dark-only

The site is dark-only by design (the arcade is dark; the games are dark; the old "light" palette was a copy of the dark one). Each playable mix has one calibrated brand palette in [`MixThemes`](../ScoreTracker/ScoreTracker/Services/Theming/MixThemes.cs):

| Mix | Identity (from the games' own art) |
|---|---|
| **XX** | Violet-black ground, dueling magenta + cyan neon, XX-logo yellow accent |
| **Phoenix** | Cosmic blue ground, electric-blue chrome, fire and gold as accents |
| **Phoenix 2** | Acid green on teal space, electric magenta accent |
| **Rise** | The comic-pop PC game: R!SE yellow on ink-navy, the profile's hot pink and cyan as secondary and accent |
| **Rise Arcade** | The Arcade Station: aqua stepball rings on midnight water, lavender cards, the same Rise yellow as its second color |

The palette record is the single source of truth: it builds the MudBlazor `MudTheme` **and** emits the `--mix-*` CSS custom properties, so Mud components and hand-styled markup can never drift apart.

**Resolution order**: the `/Account` "Site Theme" override → the currently selected mix → Phoenix. Theme resolves once at layout init; mix switching already forces a full reload.

### Two token tiers

1. **Brand tokens** (`--mix-bg`, `--mix-surface`, `--mix-primary`, `--mix-accent`, `--mix-ink`, `--mix-glow`, …) — what makes Phoenix feel like fire-over-cosmos and XX feel like neon. These change freely per mix.
2. **Semantic tokens** — colors that carry *data meaning*. Hue is tuned per mix; **meaning and ordering never change**:
   - `--rarity-*` — the rarity ramp (below)
   - `--diff-*` — the difficulty ramp (below)
   - `--plate-*` — plate colors on the official metal ladder (PG/UG ice-blue, SG/EG gold, TG/MG silver, FG/RG bronze, `--plate-none` for unplayed)
   - `--slot-*` — legacy slot colors, the pre-Exceed song-wheel vocabulary (Crazy red, Freestyle green, Nightmare purple, `--slot-neutral` for HD/levelled co-ops). **Deliberately not the difficulty ramp**: old-scale levels don't translate to modern ones, and legacy chips render as CSS (never image bubbles) so the different look announces the different scale ([THEME-014](specs/shell/themes.md)).
   - **Grade colors** (`MixThemes.GradeHex(name)`) reuse the **plate ladder by tier** (owner, 2026-07-13, sampled from the Play Data art): SSS+/SSS = PG/UG ice-blue, SS/S = EG/SG gold, AAA+/AAA = MG/TG silver, AA/A = FG/RG copper, and everything **below A = the in-game sub-A green**. Grades still render as art in most places; these literal hexes exist for chart bars (the first text-rendered consumer). `MixThemes.PlateHex(shorthand)` is the plate sibling.
   - **Chart-type colors** (`MixThemes.ChartTypeHex(type)`): the difficulty-ball vocabulary — **red Single, green Double, gold Co-Op**. `MixThemes.UnpassedHex` is the broken-grade grey for unpassed / not-cleared / below-threshold segments.
   - `--judg-*` — the game's own **judgment** vocabulary: perfect ice-blue, great green, good amber, bad violet, miss red. Reached via `ThemeScales.JudgmentColor(judgment)`, or `MixThemes.JudgmentHex` for render targets that can't read custom properties (ApexCharts). **Mix-invariant, like the alert colors** — a MISS must read as a miss in every theme. Judgement **counts** are the one score fact that renders as coloured *text*, not art — the shared `JudgementStrip` (colour is the label, the count is the value), matching the game's own result screen; grades and plates stay images per rule 3.
   - `--life-*` — the **lifebar's** own zones: the seven rainbow stops (`--life-r1`…`--life-r7`) plus the ready-made `--life-rainbow` gradient for the visible bar, `--life-overflow` for the cool chrome above 1000 that the cabinet never shows you, and `--life-danger`. Also mix-invariant; `ThemeScales.LifeRainbow/LifeOverflow/LifeDanger` are the accessors. Introduced with the Life Calculator redesign ([LIFECALC-016](specs/score-ledger/life-calculator.md), [THEME-013](specs/shell/themes.md)).
   - `--ptype-1`…`--ptype-5` — the five **playstyle archetypes** (Pass Pusher → Perfectionist) in the chip's own grade-metal hues: FG copper, MG silver, SG gold, UG ice, PG pale ice, the summit one glowing the way `PlayerTypeChip` glows it. Mix-invariant, and deliberately its own group rather than a reuse of `--plate-*` — an archetype is not a plate, and a plate re-colour must not move it. `MixThemes.PlayerTypeHex(type)` is the accessor for render targets that cannot read custom properties ([PMBBRK-012](specs/player-progress/pumbility-breakdown.md), [RATING-014](specs/player-progress/ratings.md)).
   - `--classic-1`…`--classic-7` — the **classic** score ladder, the retired Raider.io-style ramp with its hues retuned for the dark themes (grey → white → green → blue → purple → orange → pink at the top 1%). Mix-invariant. One of the nine score color systems a player can choose (below); `ThemeScales.ScoreStyle` is its only consumer.
   - `--hue-1`…`--hue-6` — **single hue**, six lightness steps of the mix's primary, dark to bright. Per mix. Ordered by lightness alone, so it reads the same for every kind of color vision; the accessibility answer among the score color systems.
   - `--hard-mark` — the **Hardmode** mark: the red that says a chart is in the week's Hardmode list, or that a number belongs to the Hardmode pool rather than the PUMBILITY one. Mix-invariant, like `--judg-*` and `--life-*` — a Hardmode chart is a Hardmode chart in every theme. One token rather than a ramp, because it encodes membership, not degree: it paints the score badge, the gain chip, the milestone strip's rail, the session title-rail's gain segment, the feed captions, and the difficulty-bubble glow, so the same fact wears the same red everywhere. `ThemeScales.HardmodeMark` is the accessor. The glow itself is a `drop-shadow` filter rather than a border or a fill, so it haloes the bubble art's own alpha instead of boxing it.
   - `--easy-mark` — the **difficulty glow's** green end: the mint that says a chart is one of the most-held in its folder, the opposite end of the same weekly count the Hardmode red comes from. Mix-invariant, one token, membership not degree — the same reasons as `--hard-mark`, and drawn with the same three stacked `drop-shadow`s (`.bubble-easy` beside `.bubble-hardmode`) so the two ends read as one family. **Mint, never the theme's green**: the glow only renders on Phoenix 2, whose primary, links and emerald rarity step are already green, and a halo in the same hue reads as theme chrome rather than as a fact. `ThemeScales.EasyMark` is the accessor. The glow is its own account setting, **Show difficulty glow**, on by default ([HMLIST-006](specs/chart-intelligence/hardmode-charts.md), [HMLIST-010](specs/chart-intelligence/hardmode-charts.md), [HMLIST-011](specs/chart-intelligence/hardmode-charts.md)).
   - `--vary-1`…`--vary-5` — **variability**, how far apart a peer group's scores sit on one chart, from *Very consistent* (cool cyan) through *Mixed* (the muted grey) to *Very split* (hot). Five levels, mix-invariant, `ThemeScales.VariabilityColor(level)`. It is a scale of disagreement, not of quality, which is why it is neither the rarity ramp nor the difficulty ramp — and **the word always prints beside the colour**: a Compact tile's dot carries the level name in its tooltip, a card body's meter is followed by the word. Introduced with the PUMBILITY peers page ([PMBPLAY-012](specs/player-progress/pumbility-play.md), [PMBPLAY-016](specs/player-progress/pumbility-play.md), [PMBPLAY-017](specs/player-progress/pumbility-play.md), [PMBPLAY-018](specs/player-progress/pumbility-play.md), [PMBPLAY-019](specs/player-progress/pumbility-play.md), [PMBPLAY-021](specs/player-progress/pumbility-play.md), [PMBPLAY-025](specs/player-progress/pumbility-play.md)).

Consumers never look up hues. C# code calls the [`ThemeScales`](../ScoreTracker/ScoreTracker/Services/Theming/ThemeScales.cs) façade; markup uses `var(--…)`. Both return token references, so components stay theme-blind.

### The two semantic ramps

PIU's own visual language converges across judgments, grades, and plates: **red means danger, blue means elite, and achievement climbs bronze → silver → gold → blue**. The ramps adopt that language instead of inventing one.

**Rarity** (how good is this relative to the population — percentiles, leaderboard positions). Starts at **neutral grey, never red**: a low percentile is *common*, not a failure. Bands name their color on purpose — show-don't-tell survives localization:

| Band | Percentile | Reads as |
|---|---|---|
| Common | bottom 25% | neutral grey |
| Silver | 25–50% | silver |
| Emerald | 50–75% | green |
| Gold | 75–90% | gold |
| Sapphire | 90–99% | ice blue |
| Prism | top 1% | near-white chrome + full glow |

Percentile semantics are the established `ScoreRankingRecord.Ranking` convention: fraction of the comparable population at or below you, 1.0 = first place. A board that colors a printed place (`#1`, `1/8`) reads it through `ThemeScales.PlaceStyle(place, field)` — `(field − place + 1) / field` — so #1 is the top band on a board of any size, tied rows share a place and its color, and a place outside the field reads Common. Because gold is inherently brighter than sapphire, hue luminance can't order the bands — the **printed standing** always renders alongside the color (`#6 of 94 peers`), and that is the ordering channel.

**Your own scores are colored by your standing among your peers — and the player chooses both the peers and the ramp** ([peers and score colors spec](specs/rivals/peers-and-score-colors.md)). The `/Account` dialog picks the peer sources (rivals, competitive level, PUMBILITY peers, any community incl. region and World — a union), one of nine color systems (the rarity ramp above is the default; classic, letter-grade metals, podium, single hue, result screen, three steps, actual letter grade, none) and one glow rule. **Glow is a threshold signal** (owner, 2026-09-05: *"the color is the spectrum"*): one rule — Perfect Games only · Top N places · Top N% · under N points from the next grade · the last N% of a grade · Off — and one strength (`.rarity-glow-2`) for whatever it lights, with one exception: the two grade rules, which measure a score against its next grade rather than its peers, may instead **brighten the closer the score gets** — faint where the window opens, full at the line ([PEERS-016](specs/rivals/peers-and-score-colors.md), [PEERS-017](specs/rivals/peers-and-score-colors.md), [PEERS-018](specs/rivals/peers-and-score-colors.md), [PEERS-019](specs/rivals/peers-and-score-colors.md)). Off switches off the Perfect Game glow too. The `.rarity-glow-1..3` ramp survives for the surfaces that never meant standing (title rungs, folder chips, the widget's headline number). Every such score renders through `PeerScore`, which tap-opens the standing popover — never a hover tooltip, because a phone has no hover.

⚠ **A percentile is stored one way and shown the other, so printing it needs the flip.** `1.0` is first place; "top 1%" is first place too — `TopShare` in `PhoenixRecap.razor` takes `1 − percentile` at the call site for exactly this reason. Prefer printing a **place** (`#6 of 94 peers`) where a rank is available: it carries the same fact, cannot be read backwards, and needs no threshold rule for the top of the board. The session score row and the Discord score card both do this, in the same words.

**A card's border says which claim it carries, and gold means "this one counts".** **To-Do outranks every other border** (owner, 2026-09-12: it "overwrites other boarder colors") — every other state reports something the record already knows, while To-Do is the one the player put there, so a pass or a custom state that could hide it would break the flag. Below it the language is owner-locked — solid success = passed, dashed info = To-Do, dashed success = passed in another mix, dotted grey = played and not passed — and Hardmode adds the one state a PUMBILITY surface needs: **solid `--rarity-gold` = in your top 50**, taken from the share card's own "Top 50 — combined" boundary so the same fact wears the same colour in the page and in the download. Gold outranks green where both apply, matching the card composer's precedence (Top 50 before Pass). On `/Pumbility/Hardmode` that makes the three states read at a glance: gold counts, green you cleared but it does not count here, plain is the chart you have not played. Every one of these is a claim about **your** record, so a card showing someone else's — a board player's Top 50 — wears none.

**Difficulty** (how hard is this chart relative to its level — tier lists). The familiar green→red heat, `TierListCategory` → `--diff-*`. Red is at home here exactly because the rarity ramp refuses it.

**Direction of change** (a chart moved between mixes — the `/MixChanges` diff) borrows two steps off that same ramp rather than inventing a third scale: warm `--diff-hard` means the game now calls it harder, cool `--diff-overrated` means easier. Deliberately **not** red/green — green already means "easy for its level" two paragraphs up, and up/down is polarity, not good/bad. Both directions print their arrow and numeric delta alongside the colour (rule 8), and a diverging encoding uses **one scale for both sides**: px-per-chart above and below the midline must match, or the smaller side is a lie.

**A folder is how players navigate a big list, and `FolderPicker` is that navigation.** A page holding hundreds of charts shows **one folder at a time** rather than every group stacked into a scroll (owner, 2026-07-26, on the mix diff). Where a host's data is sparse, it passes `IsEnabled` and the picker greys the folders it has nothing for — dimmed, never hidden, because the holes are the map of where the change landed — and its ◄ ► steppers skip straight to the next folder that has something. A type whose every folder is empty has its tab disabled, and the grid opens on one that isn't.

### The viewport ladder

One ladder, sitewide. A page picks the rungs it needs; it does not invent its own numbers.
Every rung below is MudBlazor's breakpoint scale or a device the site is actually field-tested
on — the tablet and fold widths are measured, not rounded guesses.

**Four classes, and the rungs between them** (owner, 2026-08-05). Think in classes, not device
model numbers — a class survives the next hardware refresh and a pinned device width does not:

| Class | Rung | The shapes in it |
|---|---|---|
| **Desktop** | **≥ 900** | Laptops, landscape tablets (iPad Air/10th gen land at **1180**, Pro 11" at **1194**), portrait 12.9" iPads (1024) |
| **Tablet** | **700 – 900** | Portrait tablets. Note the real range is **820 – 1032** and straddles the top rung: an iPad Air is 820 portrait, a Pro 13" is 1032 |
| **Fold unfolded** | **500 – 700** | ~700 wide, aspect ~0.84 — **taller than 1:1**. ⚠ A Z Fold 7 runs a little **above** 700, which puts it in the tablet class. That is the right outcome (it genuinely has tablet-class room) but it means 700 is the class *floor*, not the handset — measure a real one before any rule leans on where it lands |
| **Mobile** | **< 500** | Phones, and a fold's cover screen |

⚠ **`768` is dead as a tablet width.** It is the 2010-era iPad and no tablet in circulation
reports it. It survives in the FT matrix ([PAGE-001](specs/shell/page-loading.md)) as a record
of a test that already ran — don't pin new work to it.

The rungs the codebase already turns on, and what each one carries:

| Rung | Where it comes from | What moves |
|---|---|---|
| **1280** | Mud `Lg` | Tier Lists folds into Play ([NAV-003](specs/shell/navigation.md)). Picked over a tighter ~1150 so that landscape iPads (1180/1194) sit on the folded side rather than rendering every nav label in their tightest configuration |
| **960** | Mud `Md` | The shell's desktop/mobile switch |
| **900** | the Desktop rung | The chart page's hero goes two-column, and the PUMBILITY presence graph turns its titles across. Below it — the Fold unfolded, portrait tablets, phones — the graph runs titles down, as it always does in the dialog ([PRESENCE-015](specs/chart-intelligence/pumbility-presence.md)) |
| **760 / 600 / 500** | the boards | A board sheds one column at a time: song titles step aside at 760, long labels fall back to short forms at 500. **Figures never stack — every value keeps its own column** |
| **`(min-aspect-ratio: 1/1), (min-width: 700px)`** | the More sheet | Squarish-or-wide gets the icon grid, narrow-and-tall the drill-down. **The width floor carries both the portrait tablet and the fold** — both are taller than 1:1 and both fail the aspect half, so the floor is the only thing keeping either off the phone treatment. That is why it is 700 and not a rounder number |
| **`max-height: 520px`** | the session breakdown | The rule no width query can express — see below |

**Two shapes any width-only ladder gets wrong:**

- **Landscape phone, 844 × 390.** A width rule stacks the layout at 844px when *height* is the
  scarce axis — exactly backwards. `max-height: 520px` compresses the vertical budget and
  *un-stacks*. It keys on height rather than aspect on purpose, because a landscape tablet
  (1024 × 768) is also wider than 1:1 and must **not** compress.
- **Portrait tablet.** Wide in pixels, still short of horizontal room. The Rivals compare table
  is the worked example — `(max-aspect-ratio: 1/1), (max-width: 599.98px)` drops it to grade art
  and two score stacks. Prefer **grade art over a printed score** when a row runs out of room:
  the art is narrower than the number it replaces, and rule 8 is already satisfied by the score
  riding the tooltip.

⚠ **Never place a breakpoint within a scrollbar's width of a target device.** A media or
container query measures the **content box**, and a scrollbar takes 2px (overlay) to ~15px
(classic) off the nominal width — so a rule at 899 flips a 900px viewport one way on macOS and
the other on Windows. Leave a margin, and never sit a rung directly on a device's nominal width.

⚠ **A fold changes its viewport mid-session.** The shell renders once per document with no
circuit to re-render it, so anything that must survive an unfold has to be a media query —
CSS, never Razor ([NAV-003](specs/shell/navigation.md), [NAV-014](specs/shell/navigation.md)).

⚠ **A fixed-width overlay has to fit the narrowest rung, and nothing checks that for you.**
MudBlazor 8.15 sizes a temporary drawer `width: var(--mud-drawer-width)` and puts no `max-width`
on it anywhere, so a drawer declared wider than the glass hangs off the edge it is anchored to —
and a drawer scrolls vertically only, so nothing brings it back. `/Charts`' 420px filter drawer
sat **30px** past the left edge of a 390px phone, taking the low end of every range slider's track
with it; the same 420px fits a fold's *unfolded* screen exactly, which is how it read as a
mobile-only slider bug. `site.css` now caps every temporary drawer at `max-width: 100%` sitewide
(`max-width` beats `width` whatever the specificity, and a fixed element resolves the percentage
against the viewport, so a declared width still applies wherever it fits). Measure any new overlay
against the Mobile rung anyway — and note that **measuring a drawer the moment it opens reads its
225ms slide-in's first frame**, which parks it a full width off the anchored edge and looks exactly
like the bug. Wait for `getAnimations().every(a => a.playState === 'finished')` first; an empty
list settles immediately, which is right under reduced motion.

---

## 2. The rules

**1. The answer lives above the fold.** Every page has one job; the answer to that job is visible without scrolling at 390×844 (a phone) and instantly at desktop. Filters, explanations, methodology, and history come *after* the answer, never before.

**2. Show, don't tell — the jacket is the identifier.** Players recognize song art faster than song names. Encode with the game's own vocabulary first: jacket art, red Single / green Double bubbles, grade art, plate metals, the two ramps. Text labels are the fallback; tooltips are the footnote. If a number can be a bar, bubble, or color, it is one — with the number still present (see rule 8).

**3. One concept, one component.** Difficulty is always `DifficultyBubble`; a grade is always `LetterGradeIcon` (or `GradeBandIcon` where the value is a world-first band string and the top rung is the perfect-game plate); a score is always `ScoreBreakdown`; a player is always `UserLabel`; where your counts sit in a cohort's spread, level by level, is always `LevelSpreadChart`. A new visual concept means a new shared component in `Components/` — never a page-local restyle of an existing one.
   **A named band of charts is always `TierSection`.** A list you read as a reference rather than work through — another player's fifty on the Official Leaderboards — passes `Collapsible="false"`: the same stripe, name and count, drawn as a heading with no chevron and nothing to press.
   **A component owns its own narrow-width behavior.** `UserLabel` is the worked example: it renders its own `.user-label` flex row (avatar pinned, name the only part allowed to shrink, `max-width:100%`) so *every* bounded caller truncates the name. Left to callers, each one re-derived it and the ones that didn't printed a bare "…" for anyone with a country flag — the label overflowed as a single atomic box and the container's ellipsis swallowed it whole. A caller's job is to bound the width; the component's job is to survive it.
   **Identity is paint before it is furniture.** The same label carries the country as a *faded underlay* behind the **name** (`--label-flag`), never as a picture in front of it and never under the avatar — a face is a picture already, and a flag washed under one reads as a printing error rather than as a country. **A flag keeps its own aspect, at one size for every name** (`aspect-ratio: 11 / 7` with `background-size: contain`, never `cover`): the underlay's box takes its height from the row and its width from the flag's own shape — every country PNG is 22×14 — so the flag sits at the head of the name at row height whether the name is two letters or twenty, and a long name simply has bare board after it. When the box was the name's width instead, both sizing modes failed at an end: `cover` cropped a flag to a blown-up horizontal slice (Germany a red bar, Japan a white one), and `contain` shrank it below row height the moment a name was short, so the country ended early for exactly the players with the shortest ones. A 15px flag and its gap cost ~26px of the name's room, and on a phone that is most of it: the community rankings' Player column resolves to ~96px there, so a flagged player printed four letters and an ellipsis. Country flags are also a *weak* identifier at 15px — half the world's are three coloured bars — so the country's **name** rides the label's tooltip beside the game tag, where it can actually be read, and the wash carries recognition rather than information. This is the general rule for any attribute that decorates an identity rather than distinguishing it: paint it, don't seat it in the row.
   **The avatar belongs to the label, at the caller's size.** Boards that drew their own avatar beside the label hand it over (`ShowAvatar`), because the wash cannot be owned by the component while the thing it has to clear lives outside it. **Every avatar is a circle** — shape is the component's, not the caller's; the community rankings' square was the last holdout and one board wearing a different face shape read as a bug rather than a variation. Only the size is per-caller (`AvatarSize`): 20px on the challenge boards, 24 on the widgets, 26 on the community rankings. Rows the site cannot name (your own "You" row, a deleted account, an Official-scope board tag) have no label to draw a face, so they keep a standalone avatar.
   **A score is the stacked grade-and-plate, everywhere a row or card prints one** (owner, 2026-09-05: "everywhere we can … will make song names show a bit more on mobile"). `ScoreBreakdown Stacked="true"` renders the `.sbd-score-stack` grid — grade over plate at 11px in one column, the number beside them spanning both rows — so the pair is exactly as tall as the score and the song name keeps the width. The Player page's head-to-head and the chart boards were the idiom; the session rows, the MoM boards and cards now wear it too, and `PeerScore` carries it through as `Stacked`. Side-by-side icons at 20px are the exception a wide, uncrowded surface has to argue for, not the default.
   **The difficulty bubble comes before the song image, always** (owner, same day: "I think we get that wrong in a few places"). A row reads bubble → jacket → name, in that order: the bubble is the fastest thing to recognise at a glance, the jacket the second, the name the fallback. `SessionScoreRow` had the jacket first and was corrected; a new row that puts the jacket first is a bug, not a variation.
   **The difficulty bubble has no tooltip** (owner, 2026-10-03: the chart details dialog is everywhere now, and the tooltips had "gotten extremely noisy being on in most places" and were buggy on mobile). A chart's details live in the chart details dialog, which nearly every chart row opens; a popover on every bubble repeated what the row and the dialog already show, and on touch a tap focused the bubble and left its tooltip stuck open. The bubble is not a tab stop either — it was focusable only so the tooltip had something to open on. Its one piece of hover text is a native `title` on a **glowing** bubble naming which end of the folder it marks ([HMLIST-006](specs/chart-intelligence/hardmode-charts.md), [HMLIST-010](specs/chart-intelligence/hardmode-charts.md), [HMLIST-011](specs/chart-intelligence/hardmode-charts.md)): the red/mint glow is a color encoding, and rule 8 says it cannot travel alone. Don't add a tooltip back; put a new fact about a chart in the dialog.
   **The score straddles the jacket's bottom edge, always — and the song name rides above it.** This is the default for every chart card
   (owner, 2026-09-12: *"That's the default we are using for chart cards"*), so it is `TierListChartCard`'s job and not a per-page decision: the
   PUMBILITY pages, the tier lists, the session pages and the chart dialog all get it from the one component. The score (or the letter grade and
   plate, or a legacy grade) is the card's anchor, centred on the divider so it reads as belonging to both the art and the card; a song name goes
   **above** it, on the art, rather than displacing it. Measured, because it looked right and was not: with a name shown the score sat **5.6px below**
   the edge and with names off **1.6px above** it, and the named card was 7.2px taller, so a folder of cards had neither its numbers nor its bottoms
   in line. The cause is worth knowing, because the obvious markup reproduces it: the head is a bottom-justified flex column pulled up 30px onto the
   jacket, so a name added a line to a box whose TOP was pinned — the box grew downward and carried the score with it. The name is therefore taken
   out of the head's flow (`position: absolute; bottom: 100%`) **when there is a score**, which makes the head's height, and so the score's position,
   independent of whether a name is shown. With no score the name stays in flow and takes the edge itself, there being nothing else to anchor. The
   jacket's scrim reaches its midpoint at 62% rather than sliding straight from 55% to the bottom, because the name now lands higher on the art than
   it used to. Two positions follow from "the score is the anchor", and both were field-test corrections (owner, 2026-09-12: *"song name and pumbility
   chip too high"*): the name hangs off the SCORE's top edge, not the head's — against the head it floated 14px clear with a band of bare artwork
   between the two lines — and **a printed corner value sits ON the score's line**, at its end, rather than taking a line of its own above the
   artwork. It falls back to the name's line only when there is no score for it to sit beside.

   **A chart card's song name stops where its printed value starts.** `TierListChartCard` prints the name at 14px, and in Comfortable a printed corner value — the PUMBILITY gain on Play, what a chart is worth on Breakdown — takes the end of the name's own line, with the name the only part of that line allowed to shrink. A long name therefore ends in "…" right before the value. Parked on the jacket's corner instead, the value covered the end of the name line, "…" included, so names read as running underneath it (owner, 2026-09-11: 14px, and the value stays bottom-right even though about a third of names get cut beside a pool value). Two layout traps kill a "…" silently, and both had shipped: `text-overflow` on a `display:flex` element never draws — the text clips mid-letter and a `flex:none` sibling after it is pushed out of view (the similar-charts card lost its link icon), so the text needs its own element with `min-width:0`; and a `MudTooltip` root is `inline-block`, so inside a block parent it grows to the whole name and the ellipsis on its child never engages (the randomizer tile) — a flex column stretches it, anywhere else it needs `display:block` from a parent-scoped selector, because the root's own classes win at equal specificity. A truncated name still owes the full name a tooltip (rule 7).

   **A card says "clickable" with a ring, not by lighting its artwork.** Hover puts a `--mix-primary` ring outside the card — the treatment
   `.sbd-card` uses on the session pages, which is where the owner pointed (2026-09-12) — and deliberately does not touch the border, because that
   border is owner-locked state language (dashed info = To-Do, solid success = pass, dashed success = another mix, solid gold = your top 50) and a
   hover that recoloured it would overwrite what the card is telling you. Only the two regions that actually open the chart arm the ring, the jacket
   and the head; the body's chips and captions do not, so hovering them promises nothing. Brightening the jacket was the old treatment and went with
   the play button that used to cover it: a full-bleed control that autoplayed a video when you clicked the art, which is not what a player clicking
   a song jacket is asking for.

**4. No raw color literals.** ⚙ *Ratcheted by `UiColorTokenTests`.* UI code under `Pages/`, `Components/`, and `Shared/` reads theme tokens, not hex strings or `Colors.*` constants. The allowlist is launch-day debt and only shrinks; each page overhaul burns down its own entries. (Exception by design: the Phoenix Recap deck is self-styled slide art and stays allowlisted.)

**Comfortable is two cards per row at phone width.** The grid is `auto-fill` against a 170px minimum, which needs ~350px of content box for a second column — a narrow handset has less once the page's padding is out, so the tiles went full width and a fold showed two charts. Below 480px the column count is stated (`repeat(2, minmax(0, 1fr))`) rather than derived. Compact is exempt — the rule names `.tier-card-grid:not(.tier-card-grid-compact)` — and its 96px minimum fits three across on the same screen. (Owner, PUMBILITY-targets field test round three: *"there's thin mobile phones that are showing 1 per row right now"* — it landed on both the tier lists and the PUMBILITY page, which share the grid.) Until 2026-10-04 the rule named every `.tier-card-grid`, and at equal specificity it came after the compact grid, so Compact fell to two across on every phone while this paragraph said it did not.

**5. Density is a setting, not a redesign.** Three sanctioned densities — **Comfortable** (cards), **Compact** (the jacket "sticker sheet"), **Table** (rows) — stored per user **per page** in UiSettings under `Density__<Page>` (e.g. `Density__TierLists`): players use different densities for different tasks, so the choice travels with the page, not the site. A collection page picks its default and honors the stored choice; it never invents a fourth mode. (Landed with the tier-list overhaul; the previously reserved `Universal__Density` key was retired unshipped.) A list that lives inside another page — a player's Top 50, a board row's expansion — pins one of the three instead, with no toggle and no stored key: a choice among the sanctioned modes, not a fourth.
   **A leaderboard is compact rows, not a table, and the Official Leaderboards rankings board is the golden standard** (owner directive, official-leaderboards field test rounds 5–6). Every board of ranked entities — rankings, chart boards, weekly boards — renders one dense flex row per entry: place and week delta left, identity next, payload (rating, score, archetype chip) right-aligned in a tail, wrapping instead of side-scrolling, no density toggle and no per-row card. When a board genuinely needs table semantics — sortable columns, like a player's placements sheet — it keeps the `<table>` but wears the same skin: flat transparent surface, hairline separators (`--mix-ink` at ~12%), tight row rhythm, quiet uppercase headers. Never a card around a board, never heavier lines than the rankings rows. Real tables — numeric matrices like the What It Takes ladder — are exempt: they *are* tables and keep table styling. The skin itself is sitewide vocabulary in `wwwroot/css/site.css` — `.olb-rank-card` for a row, `.olb-board-table` for the table variant, `.olb-rank-tail` for the payload, `.olb-row-me` / `.olb-row-community` for the glows — so a new board wears the standard by using the classes, not by re-deriving them. 

**6. Filters are furniture.** The filter entry point and its active-filter chips (labeled, removable) sit in a content bar directly above the list they affect; the full panel lives in a drawer; at phone widths the bottom action bar keeps filters thumb-reachable. Filters never push the answer below the fold. The sticky toolbar is reserved for controls that change *what data* you're looking at — presentation controls (density, download, filters) travel with the content instead. (Amended in the tier-list overhaul field test; previously the filter row itself was sticky.)

**7. Design for +40% text.** Eight-plus locales; Portuguese and French run long, CJK runs dense. Every string goes through `L[…]`, new keys land in **every** locale in the same pass (glossaries: `LOCALIZATION-<locale>.md`), no fixed-width labels, no truncation without a tooltip. **Universal terms never translate**: in-game memes ("Why Don't You Get Up and Dance, Man?") and community proper nouns (Chabala, PIU Center, PG) keep their original value in every locale — as does the piucenter **badge vocabulary** ("Anchor Runs", "Twist 90"), which routes through `L[…]` so translating it later is a resx change, but ships English everywhere ([chart skills spec](specs/catalog/chart-skills.md)).

**8. Color is never the only channel.** Every color encoding pairs with a second signal: a colored score's printed standing (a place where one exists, a percentile otherwise), pass/fail borders + icons, S/D bubbles + the S/D numeral. Verify new encodings under a colorblind simulator before shipping.
   **The grade ring** (`QualifierChip`, [qualifiers spec](specs/event-competition/qualifiers.md)) is the worked example of why: a jacket ringed in its letter grade's metal reads at a glance and costs a third of the width that grade art does, which is what lets a ten-chart top N fit a board row. But the ladder is **deliberately not injective** — `MixThemes.GradeColors` gives SS+/SS one metal, as it does S+/S, AA+/AA and A+/A — so the ring can never travel alone. The rating prints under every chip and the exact grade and score ride the `title`. Reuse `MixThemes.GradeVar`; never re-derive the mapping.

**9. Loading looks like the layout.** Skeletons match the shape of the content they become — never a lone centered spinner on a data page. Empty states name the action that fills them ("Import your scores to light this up"), not just the absence.

   **A wait the page cannot shorten gets the patience card** (`PatienceCard`, landed with the PUMBILITY projection cache). It stands in for a **whole region**, full width with its contents centred — not one slot inside a region beside a pulsing skeleton, which reads as a second thing still loading next to the thing that is telling you so (owner, 2026-08-08). It prints **two lines with two owners**, and the split is what makes it reusable: the page supplies the explanation, so it is always specific about what is being worked out and why it is slow, and the card supplies a flavour line drawn from a shared pool that says nothing about any page's work, so it can never be wrong somewhere it was not written for. The phrase is drawn **once per load** through `IRandomNumberGenerator` — one that rotates while you wait pulls the eye back to the thing you are waiting on. Adding a page to the pattern is one component and one sentence; adding a phrase is one key in nine locales, and the pool has no fixed size.

**10. Thumbs first on mobile.** Primary navigation and primary actions live in the bottom third at phone widths (the bottom nav is this rule applied to the shell). The top corners are for identity and context, not workflows. Action-heavy pages claim the bottom third through the **page dock** (`PageDock` component → shell slot above the bottom nav): scrolling down slides the nav away so the two bars only coexist at rest, and the nav's items never move or reflow. **Focus mode** (`PageDock FocusMode`) drops the shell chrome entirely for takeover tasks — kiosk-style flows like tournament drafts — and the page owes the user an explicit exit affordance in return. A page that registers no dock gets the unchanged shell. (Landed with the randomizer overhaul, [NAV-016](specs/shell/navigation.md).)

**11. A destructive form arms itself, and its button names the damage.** Two patterns from the
delete-my-data pass, and both generalize. **The armed-form gate**: a destructive form renders
*visible but inert* until an explicit opt-in — never hidden behind an expander, because a hidden
form makes people hunt and hunting makes them determined; visible-and-inert lets someone read what
it offers and talk themselves out of it. **The blast-radius button**: a destructive confirm says
what is about to happen — *Delete my Phoenix scores* — rather than *Confirm*. The count and the
scope outperform another acknowledgement checkbox, and they fix the failure mode where nobody can
tell what a control is about to take. Derived values that are recomputed from what is being deleted
are stated as a consequence, never offered as a checkbox.

**12. A control the finger is holding never round-trips.** For the length of a gesture the
browser owns the control's position; the circuit hears the release and nothing before it.
Rendering the live value instead puts the thumb on the wire, and the failure is not slowness but
*wrongness*: the server answers each `input` event with a value one latency old, Blazor writes it
back onto the input, and the thumb is pulled backwards under the finger for as long as the drag
lasts. Throttling cannot fix it — the stale write is the bug — and it is invisible on localhost,
where the round trip is a millisecond, so it only ever shows up in a field test. `RangeSlider` is
the worked example: Blazor renders the *committed* range, [range-slider.js](../ScoreTracker/ScoreTracker/wwwroot/js/range-slider.js)
paints the fill and the readout from the inputs' own values in between, and C# ships its wording
for every stop on the track so the script never re-implements a format. Its thumbs also **cross and
swap ends** rather than clamping against each other, because clamping mid-drag was the same
backwards yank by another name — and two thumbs parked on the same value could not be separated at
all, the second input in the DOM winning every overlap and having nowhere to go. The rule
generalizes to anything that follows a finger: a scrub bar, a reorder drag, a resize handle.

Typing is the same fight one key at a time. A raw `<input>` or `<textarea>` that renders
`value="@x"` beside its own `@oninput` writes every keystroke's text back one round trip late, over
whatever was typed since: on the live site the chart comment box lost keys, and what survived split
between two copies of the text that the field flipped between (2026-10-18). A text field binds with
`@bind="x" @bind:event="oninput"` instead. Only `@bind` tells the renderer the browser already holds
the typed text, so a keystroke's render writes nothing back; the counter and the Submit button still
follow along from the server, a round trip late, which is harmless. MudBlazor's fields guard against
this on their own and need nothing. `LiveValueWriteBackTests` fails a page that hand-rolls the pair.

**13. A reference page is real HTML, and its interactions are a script, not a circuit.** A page
whose job is to be found and quoted — the PUMBILITY calculator is the worked example
([PUMBILITY calculator spec](specs/player-progress/pumbility-calculator.md)) — renders static SSR with *everything a
reader could want to cite* in the markup: every constant, every table, every variant (both chart
types, both in the HTML). What moves on the page — a type toggle, a click-to-highlight, a small
calculator — is one vanilla module under `wwwroot/js/` served through `@Assets`, working on the
markup and on a JSON block the server emitted from the same source of truth the markup came from.
The script owns no data of its own, so it cannot disagree with the page; without it the page loses
a convenience, never a fact. Islands are for things that need a server round trip. A page-scoped
value ramp on such a page (`pc-ramp-0…9`) is a set of classes built with `color-mix` on the mix's
tokens, never a literal.

**14. A masked field tells password managers what it is.** ⚙ *Ratcheted by
`PasswordFieldAutofillTests`.* MudTextField renders its input with no `name` and no
`autocomplete`, and a bare masked field fails in one of two directions: a credential field a
manager cannot find (so nothing fills — the import page sat invisible while `/PiuGameLogin`
worked), or a secret field it guesses at (offering to fill a piugame password into a webhook
header). Every `InputType.Password` field therefore carries a bundle from
[`PasswordManagerHints`](../ScoreTracker/ScoreTracker/Services/PasswordManagerHints.cs) in its
`UserAttributes`: the piugame credential pair takes `PiuGameUsername` / `PiuGamePassword` — the
values are shared, not copied per page, because managers key a saved entry on our domain, so
identical attributes are what let the entry saved on one surface fill all of them — and a masked
secret or token takes `NotALogin` (`autocomplete="off"`), whose masking is for shoulders, not for
credential storage. No `<form>` wrapper on circuit-rendered surfaces: an action-less form makes
Enter navigate; the attributes alone are the discovery signal.

---

### Writing a PUMBILITY figure

**Nothing below the presentation layer rounds a PUMBILITY value. Period, no exceptions**
(owner standard, 2026-08-09). A pool is fifty per-chart figures that each carry a real
fraction, so a value rounded early compounds its error and — worse — two surfaces that round
at different points disagree about the same account. That is not hypothetical: a session card
read 17,195 while the PUMBILITY page read 17,173, because one summed fifty doubles and
truncated once and the other truncated fifty times and then summed.

Doubles travel all the way to the razor. What happens there depends on **where**:

| Where | What | How |
|---|---|---|
| **The PUMBILITY section only** (`/Pumbility`, `/Pumbility/Pool`, `/Pumbility/Phoenix1`) | your total pool, and each chart's contribution | `ToString("N2")` |
| Everywhere else — sessions, the Account Stats widget, community boards | a pool total | `ToString("N0")` |
| Anywhere | a **gain** | `PumbilityFormat.Gain`, or the `PumbilityDelta` component |
| Anywhere | a **threshold** — a title rung, a "next at" target | `ToString("N0")` |

**Decimals are a PUMBILITY-section feature, not a sitewide one** (owner, 2026-08-09, reversing a
one-day-old sitewide-N2 rule). Two decimals everywhere was tried and it disrupted layout across the
site: a pool total is a five-figure number and three more glyphs is a real cost in a dashboard tile,
a board cell or a session band. The section that exists to explain the number is where the precision
earns its space; everywhere else the figure is an identifier, and the decimals are noise.

The Official Leaderboards pages are a separate case and unchanged: they render `N2` because they
quote piugame's own board, which prints two decimals.

⚠ **This is a display rule and only a display rule.** Nothing below the razor rounds — the same
pool feeds an `N0` tile and an `N2` hero from one unrounded double.

The gain rule is **as much precision as the size needs and no more**: whole at 10 and over,
one decimal from 1 to 10, two below 1 — **truncated** at every rung, because a gain that reads
higher than the pool moved is a promise it did not keep. Truncation applies to the magnitude,
not the signed value: `Math.Floor(-0.5)` is `-1`, which overstates a loss the same way.

`PumbilityDelta` takes a `Marker` ("+" on a badge, "▲" on a board) because those surfaces
genuinely differ and both spellings predate the component.

## 2b. When a mix cannot answer the page

Every route reaches every mix. A page that has nothing to say for the mix in view says so on
arrival — it is never hidden behind a redirect, and it never renders zeros as though they were
measurements. `MixUnavailableNotice` (`Components/`) is the one component for this, and it takes a
**kind**, because the two sentences are different promises:

| Kind | Reads | Use when |
|---|---|---|
| `Unsupported` | "PUMBILITY isn't a thing in Prex 3." | the concept does not exist for that mix and never will |
| `NotYetBuilt` | "Titles aren't available for Prime 2 yet." | it exists for that mix and the site has not built it |

Telling a Prex 3 player to come back for titles that are never coming is a lie; telling a Prime 2
player the concept never existed writes off real work. The caller picks, because only the caller
knows which it is.

Three things follow:

- **Prefer a working answer to a refusal.** Where a fallback is honest, clamp instead of refusing —
  the Official Leaderboards and PUMBILITY frames show Phoenix for every older mix, which is what
  XX has always done there. The notice is for pages that cannot fall back without lying, which in
  practice means anything per-mix by identity (Titles: a title's name is its key).
- **Hiding a nav link is a separate decision from blocking a route.** Nav scoping lives in
  `MixCapabilities`; the route still works, and the page still explains itself to anyone arriving
  by bookmark.
- **Widgets degrade one card at a time**, not a page at a time — `WidgetHost` reads the
  descriptor's `SupportedMixes` and keeps the card's slot. A card that vanished on one mix and
  returned on another would read as a bug rather than a rule.

## 3. Enforcement

- **`UiColorTokenTests`** (ArchitectureTests) scans `Pages/`, `Components/`, `Shared/` for hex literals and `Colors.*` constants against a shrink-only allowlist. Exceeding an allowance fails; dropping *below* one also fails until you lower the entry — that's the ratchet.
- **`PumbilityPrecisionTests`** (ArchitectureTests) scans every non-Web project for a narrowing cast on a scoring call or a `Math.Round`/`Floor`/`Truncate` on a pool, rating or gain. The allowlist is **empty** and meant to stay so. A second fact asserts the scan still reaches the files that compute PUMBILITY, so a rename cannot leave a green test guarding an empty set. Exemptions (currently just `TournamentSession`, whose scoring is whole points on an unrelated scale) are a separate list from the allowance, so "shrink-only" keeps its meaning.
- Adding a color: if it's brand, it belongs in a `MixPalette`; if it carries data meaning, it belongs in a semantic token group with a `ThemeScales` accessor. If it's neither, question it.
- The remaining rules are review discipline today. Candidates for future ratchets: `L[…]` coverage scanning, skeleton-presence checks on data pages.

## 4. Home dashboard widgets

The widget home page ([HOME-009](specs/home-page/home-page.md)) adds a vocabulary with its own rules:

- **The host owns the chrome.** `WidgetHost` renders the card frame, title, edit controls, per-cell
  `ErrorBoundary`, and the unknown-type fallback. Widget components render **bodies only** — never
  their own card, title bar, or error handling.
- **Lifecycle states are mandatory** ([HOME-007](specs/home-page/home-page.md), [HOME-014](specs/home-page/home-page.md), [HOME-019](specs/home-page/home-page.md), [QUICKREC-001](specs/home-page/quick-record-and-import-scores.md), [QUICKREC-015](specs/home-page/quick-record-and-import-scores.md)): fixed-footprint skeleton, empty state with a
  setup CTA (an empty widget is an onboarding surface, not a blank box), isolated errors, and configs
  that tolerate old blobs forever. The board never gates as a whole.
- **Sizes are presets** on the 4-column grid (`1x1`, `2x1`, `1x2`, `2x2` …), declared per widget type.
  No freeform resize. Mobile derives a single column from auto-flow order; drag is desktop-only and
  the arrows are the accessible path everywhere.
- **Mix resolution cascades**: widget config override → page default → current mix. Widgets declare
  `SupportedMixes` and clamp.
- **Config blobs are public API** ([HOME-016](specs/home-page/home-page.md), [HOME-017](specs/home-page/home-page.md), [HOME-018](specs/home-page/home-page.md)): camelCase via `WidgetConfigJson`, exported/imported and
  described by the capability schema, pinned by `Tests.Api` goldens. Changing a config record's shape
  or a `TypeId` is breaking-change review.
- **Widgets reload only when their identity inputs change** (instance id, config, effective mix) —
  edit-mode mutations elsewhere on the board must not refetch every widget. Auto-refresh is two
  opt-in signals per descriptor (owner, 2026-08-30): score-reading widgets bump when the viewer's
  **import finishes saving**, the few whose data is the post-batch analysis bump when the
  **recalculated stats land** (`RefreshOnScoreImport` / `RefreshOnStatsUpdate`); the host coalesces
  event bursts and holds any bump that arrives mid-edit until Done.
- **A reload never collapses a rendered widget.** The spinner is for the first load only; after
  that, refreshes keep the current content on screen dimmed (`dash-refreshable`/`dash-stale`) and
  swap in place. On the auto-height mobile column a spinner swap shrinks the page under a
  mid-scroll finger and kills the gesture — the "can't scroll the widgets" bug.
- Chart series colors resolve through literal-hex accessors on `MixThemes` (ApexCharts can't read CSS
  vars), all mirroring `DifficultyHex`: **chart type** = `ChartTypeHex` (red Single / green Double / gold
  Co-Op, the ball vocabulary — the By-Level Breakdown distribution lines encode S/D by this color, the
  stat by line emphasis); **grade / plate bars** = `GradeHex` / `PlateHex` (identity colors, *not* the
  rarity ramp); **rarity / completion tiers** = `RarityHex(mix, band)`; **qualitative** = `SeriesHex(i)`.
  The Competitive Level graph still uses the per-mix `MixPalette` chart pair — a candidate to unify onto
  `ChartTypeHex` so red/green S/D reads the same everywhere.
- **Chart rows/cards in widgets open `ChartDetailsDialog` on click** (browse mode only — edit mode
  owns clicks for arranging). Every catalog widget inherits this rule.
- **Per-chart leaderboards use the shared `LeaderboardDialog`** (every entry, your own row glowing
  in place — the `MaxPlaces` cap was retired in the challenges-hub overhaul; the dialog scrolls):
  the caller passes the entries and a sort direction, so an inverted board — Daily Step's weekly
  **Limbo Day**, where the lowest *passing* score wins — ranks ascending without a second component.
  Rows wear the **trust ladder** when the caller tracks provenance: ✔ officially imported > 📷 photo
  attached (the icon opens the proof) > nothing for a bare self-report (WEEKLY-010).
- **Drag is swap, not insertion**: dropping widget A on widget B trades their places; bystanders
  never move. The arrows remain the accessible and mobile reorder path.
- **Quiet scrolling**: widget inner scrollers use `dash-scroll` — no scrollbar at rest, a thin themed
  thumb on hover, and edge fades as the "there's more" affordance (scroll-aware where the browser
  supports scroll-driven animations, static bottom fade elsewhere). Touch keeps native overlays.
  **On the phone column the fade is off entirely**: cells grow to content there, so no list can
  overflow and the fade could only lie — a permanently ghosted last row that invites swipes nothing
  answers. That suppression must sit **after** the base `.dash-scroll` rule in `site.css`: every
  selector involved is a single class, and neither a media query nor `@supports` adds specificity,
  so source order is the only tiebreak. Written above them it is inert, which is how the fade
  survived two separate attempts to remove it.
- **Graphs start from `ApexChartTheming.BaseOptions` + its `WrapperClass`** on the container: frozen
  canvas, display face, palette fore color, whisper-grid, dark theme, themed tooltips. Charts layer
  their specifics (strokes, fills, axes) on top — never rebuild the base by hand.
- **Community-scoped feeds reuse the shipped vocabulary, at feed density**: the Highlights feed renders
  each big win with the Discord card's own caption emoji (👑 pumbility, 📊 peers, 🆕 folder, 🏅 title,
  💎 rare PG) in **short form** — the chip states the fact ("Top 3%", "Rare PG"), the full sentence rides
  the tooltip (owner: lean hard on tooltips; extended from the strip cards to the vertical feed rows
  2026-08-14). Titles carry **no rarity claim** — every earned title is feed-worthy ("all titles are big
  titles"), and pumbility-ladder crossings roll up into one span row per pool ("[S] ADVANCED LV.6 →
  LV.9") **in the feeds only**; the Discord session card stays un-collapsed ("many titles should feel
  like many titles", 2026-07-26). Persisted win data is structured, never pre-rendered text: the row
  localizes every caption (a UI string never rides the DB payload).

## 5. Challenge boards (Weekly Charts + Daily Step)

The `/WeeklyCharts` challenges hub ([spec](specs/weekly-challenge/weekly-charts.md)) is the first page
rebuilt as **static SSR + one island**, and it adds a small vocabulary of its own:

- **The page is a static region** ([page loading spec](specs/shell/page-loading.md) rules): `--mix-*` and semantic tokens only, no
  `--mud-*`; every number is printed alongside its color; no row depends on a Mud popover. The one
  interactive root is `ChallengeDialogHost` — Record, the shared board and chart-details dialogs, and
  the admin rotate — reached from static `data-challenge-*` controls through `challenge-board.js`.
- **State that changes *what data* you see is URL state**, so it is shareable and crawlable: the week
  (`?week=`), the monthly type (`?type=`), the suggested filter (`?suggested=all`), the pool
  (`?pool=1`). Presentation travels separately — density via `Density__WeeklyCharts` (rule 5), swapped
  in JS and persisted through `POST /Preferences/Set`.
- **Chart identity opens `ChartDetailsDialog` from everywhere** — every density and the Daily strip —
  but the jacket/name stay real `/Chart/{id}` anchors so a crawler follows the internal-link mesh; the
  island upgrades the click.
- **The trust ladder** (✔ imported · 📷 photo proof · blank) is the shared board vocabulary — see the
  `LeaderboardDialog` note in §4. It pairs an icon with a printed score, never color alone (rule 8).
- **Manual competitive entries take the mix's own plate list** — on Phoenix and Phoenix 2 the eight
  plates, left empty to record a broken run with Rough Game; on Rise and Rise Arcade the Record Score
  form's list, "Broken" then the mix's awards, left empty for a pass with no plate
  ([WEEKLY-005](specs/weekly-challenge/weekly-charts.md), [DAILY-007](specs/weekly-challenge/daily-step.md)).
  Photos are optional proof, not a gate; the enforcement lever for suspected cheaters is stated in
  the Record dialog, not yet built.

## 6. Ladder rails (Titles)

The `/Titles` overhaul ([titles spec](specs/player-progress/titles.md)) adds one piece of vocabulary, and it
generalizes to any progression the game already models as a ladder:

- **A ladder is one rail, not N rows.** Where a collection's items form a progression, the page
  draws the progression — one row per ladder, one pip per rung — rather than one row per item.
  213 titles become 47 rails. The rung carries its own state; there is no continuous fill line
  behind the pips, because ladders legitimately have holes (Expert Lv.9 is reachable without
  Lv.1).
- **A rung's fill measures from the rung below it**, never from zero, matching `CompletionFloor`.
- **A rung that names one chart shows the chart.** The detail drawer draws the site's chart card
  rather than the chart's name in a sentence, and the card opens Chart Details like every other
  chart card; a boss breaker cell carries the jacket and stepball. A rail of numbered rungs stays
  numbered — art belongs where a rung IS a chart, not on every pip.
- **Filtering fades, it does not remove.** A rail keeps its whole ladder when filtered; the rungs
  that do not match drop to 16% opacity in place. A ladder with holes punched through it stops
  reading as a ladder, and where your earned rungs sit on the climb is the thing worth seeing.
- **What we cannot compute says so.** A dashed edge plus an `official` tag marks anything whose
  progress only the official piugame import knows, and such an item never renders a partial bar —
  a 0% bar against a requirement that does not exist is a lie, not an empty state. The drawer
  explains it in words.
- **Rarity of a thing is the percentile of people who lack it**, so it rides the shipped rarity
  ramp (`ThemeScales.BandFor(1 - share)`) instead of a second inverted set of cutoffs, and the
  percentage always prints beside the colour (rule 8). The PUMBILITY Play page's **Rarity** grouping
  reads it the same way: a chart's band is the share of your peers who keep it, and each section
  names its range (*Kept by 1–10%*) from `ThemeScales.FloorOf`, the floors `BandFor` itself cuts
  on ([PMBPLAY-012](specs/player-progress/pumbility-play.md), [PMBPLAY-013](specs/player-progress/pumbility-play.md), [PMBPLAY-018](specs/player-progress/pumbility-play.md)).

## 7. Maker-facing surfaces (Community Tools)

`/Developers` and its console and debug pages are the site's first screens whose audience is not a
player ([tool directory spec](specs/community-tools/directory.md)). Two rules follow, and they bind anything
maker-facing that comes after.

- **A maker-facing surface may use maker vocabulary; player-facing copy never says "webhook."**
  On `/Developers` the word is correct, precise and shorter than any paraphrase. On
  `/CommunityTools` — the directory a player browses — the same mechanism is "this tool gets your
  scores when you import." Vocabulary follows the reader, not the implementation. The one place
  this bites is the session-mode warning, which is player-facing and must describe the *consequence*
  ("it can act as you on piugame.com, including deleting your account there"), never the mechanism.
- **A secret is shown once, and the screen says so before it is generated.** The reveal panel
  carries the copy button, the warning that this is the only time, and no way back to it. Blurring
  a value that is still in the DOM, or a "reveal" toggle on a stored secret, is worse than useless:
  it implies the secret is retrievable and teaches makers not to save it. What is stored is a hash,
  the UI shows a four-character suffix so a maker can tell two keys apart, and losing a key means
  minting a new one.

Two existing rules do most of the rest of the work here. Rule 8 (a colour never carries meaning
alone) is why a delivery's status is a word next to its chip. Rule 4 (say what you cannot compute)
is why a delivery whose body has aged out of the 7-day window renders **"Body expired"** rather
than a disabled button with no explanation.
