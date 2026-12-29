---
prefix: DLIMG
---
# Download image - a picture of the list you are looking at

## Purpose

The Download image dialog turns the list a player is looking at into one PNG they can save and share: the chart jackets
in the list's own sections, under a header that says what the list is, with a legend for its borders and a link and QR
code back to the page. The same dialog serves the tier lists, the three PUMBILITY lists and a March of Murlocs session
page, so every picture is made the same way: the player chooses what each chart card wears and which boundaries draw,
sees a small example made by the same renderer, and downloads. The choices are remembered for the next download on every
surface. Anyone may download a tier list; the PUMBILITY pages are a signed-in player's own. The header and file name of
each PUMBILITY picture, and of the March of Murlocs session picture (see MOMBRK-021), are their own pages' specs; the
tier list's sections, their colors and the borders its page draws are the Tier Lists spec's (see TIERS-006, TIERS-015).

## Requirements

### Requirement: DLIMG-001 Download opens the dialog, every time
Each surface below MUST open the "Download image" dialog every time its download control is pressed, and nothing MUST
download until the dialog's Download button is pressed.

| Surface | Its control | The picture's own header and file |
|---|---|---|
| A tier list, `/TierLists` and `/TierLists/{ChartTypeRoute}/{LevelRoute}` | the Download icon in the tools above the list, off while the list loads and replaced by a spinner while an image is made | DLIMG-013 |
| The PUMBILITY Play list on `/Pumbility` | the list's Download icon | see PMBPLAY-026 |
| The top 50 on `/Pumbility/Breakdown` | the list's Download icon | see PMBBRK-020 |
| "Your Hardmode pool" on `/Pumbility/Hardmode` | the pool's Download icon | see HARDMODE-011 |
| A published March of Murlocs session's page | the "Download image" button; a draft has none | see MOMBRK-021 |

#### Scenario: a tier list's download
- **GIVEN** a visitor is on `/TierLists/Double/20`
- **WHEN** they press the Download icon
- **THEN** the "Download image" dialog opens
- **AND** no file is downloaded

### Requirement: DLIMG-002 What the dialog offers, and to whom
The dialog MUST offer the switches below under "Chart cards" and "Boundaries", each only where the table allows it. A
visitor who is not signed in MUST be offered Song Names and Skills alone. A sub-switch MUST show only while its parent
is on, as DLIMG-004 says.

| Switch | Group | Offered when |
|---|---|---|
| Song Names | Chart cards | always |
| Letter grades, Plates, Scores | Chart cards | signed in, on a mix scored the Phoenix way (see CATALOG-002) |
| Include broken runs | Chart cards, under Scores | as Scores, while Scores is on |
| PUMBILITY | Chart cards | as Scores, where the list has PUMBILITY (not a co-op folder, not a mix without PUMBILITY); on a March of Murlocs session it is labelled "Session points" |
| Expected gains | Chart cards, under PUMBILITY | while PUMBILITY is on, never on a March of Murlocs session |
| Skills | Chart cards | always |
| To Do | Boundaries | signed in, never on a March of Murlocs session; its swatch says "Overrides every other boundary" |
| Pass | Boundaries | signed in |
| Color by letter grade, Color by plate | Boundaries, under Pass | signed in, on a mix scored the Phoenix way; each marked "PG glows" |
| Passed in other mixes | Boundaries | signed in, never on a March of Murlocs session |
| Broken with score | Boundaries | signed in |
| Top 50 PUMBILITY | Boundaries | signed in, where the list has PUMBILITY, never on a March of Murlocs session; hinted "Top 50: dotted — this chart's type · solid — combined. Not combinable with the color modes." |

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor who is not signed in is on a Phoenix 2 tier list
- **WHEN** they open the Download image dialog
- **THEN** it offers Song Names and Skills
- **AND** it offers no letter grade, plate, score or boundary switch

#### Scenario: a co-op folder
- **GIVEN** PlayerOne is signed in on the Phoenix 2 co-op ×2 tier list
- **WHEN** they open the Download image dialog
- **THEN** it offers Scores but neither PUMBILITY nor Top 50 PUMBILITY

### Requirement: DLIMG-003 The choices are remembered, one set for every surface
Every switch change MUST be saved at once under the one remembered choice `ShareCard__Options`, kept where every
remembered choice is (see ACCOUNT-014), and every surface's dialog MUST open with that same set; the dialog MUST say
"Remembered for next time" after the file name. A player who has never saved one MUST start from the defaults below,
and a saved set with every switch off MUST open with every switch off. A sub-switch MUST keep its value while its
parent is off.

| Switch | Default |
|---|---|
| Letter grades, Plates, Include broken runs, To Do, Pass, Broken with score | on |
| Song Names, Scores, PUMBILITY, Expected gains, Skills, Color by letter grade, Color by plate, Passed in other mixes, Top 50 PUMBILITY | off |

#### Scenario: one choice, two surfaces
- **GIVEN** PlayerOne turned Song Names on in the dialog on a tier list
- **WHEN** they open the Download image dialog on `/Pumbility/Breakdown`
- **THEN** Song Names is on

#### Scenario: Scores comes back with its sub-switch
- **GIVEN** PlayerOne turned Include broken runs off, then Scores off
- **WHEN** they turn Scores on again
- **THEN** Include broken runs shows, still off

### Requirement: DLIMG-004 Sub-switches ride their parents
Include broken runs MUST show only while Scores is on, and Expected gains only while PUMBILITY is on; under Expected
gains the dialog MUST say "The gain chip, with the grade you'd be expected to get beside it." while it is on and
"Your chart's current value, bottom right." while it is off. Color by letter grade and Color by plate MUST be off and
unusable while Pass is off, and turning Pass off MUST turn both off.

#### Scenario: Pass off
- **GIVEN** PlayerOne has Pass and Color by letter grade on
- **WHEN** they turn Pass off
- **THEN** Color by letter grade is off
- **AND** it cannot be turned on until Pass is on again

### Requirement: DLIMG-005 The color modes and Top 50 exclude each other
At most one of Color by letter grade, Color by plate and Top 50 PUMBILITY MUST be on: turning one on MUST turn the
other two off, the last one pressed winning.

#### Scenario: Top 50 after a color mode
- **GIVEN** PlayerOne has Color by letter grade on
- **WHEN** they turn Top 50 PUMBILITY on
- **THEN** Top 50 PUMBILITY is on
- **AND** Color by letter grade is off

### Requirement: DLIMG-006 The example is the real picture, made small
Under "Example — how it will come out" the dialog MUST show an image made by the same renderer under the switches as
they stand, from at most six of the list's charts in one row named "Example", with the surface's own header, legend
and link. On a tier list or a PUMBILITY list the example MUST NOT read the player's record: its first six charts, in
the list's order, MUST wear the states below, a mix without PUMBILITY keeping the states without scores or plates. A
March of Murlocs session's example MUST be its first six charts as played. After a switch change the example MUST
dim and redraw after a short pause, one redraw for a run of quick changes. Until an example is drawn, and on a list
with no chart to borrow, the dialog MUST show a spinner in its place.

| Chart | Its state in the example |
|---|---|
| 1st | 1,000,000 with a Perfect Game, passed, in a top 50 combined |
| 2nd | 957,320 with a Superb Game, passed, in a top 50 of its type, a gain of 2.1 at an expected 964,000 |
| 3rd | 921,540 broken, with a Rough Game, a gain of 6.2 at an expected 950,000 |
| 4th | no score, on To Do, a gain of 12.4 at an expected 964,000 |
| 5th | no score, passed in another mix, a gain of 8.9 at an expected 941,500 |
| 6th | no score and nothing else |

#### Scenario: the example follows a switch
- **GIVEN** PlayerOne's dialog on a Phoenix 2 tier list shows an example with Scores off
- **WHEN** they turn Scores on
- **THEN** the example is drawn again with 1,000,000, 957,320 and 921,540 on the first three charts

### Requirement: DLIMG-007 Downloading shows its progress and can be cancelled
Pressing Download MUST disable every switch and the Download button, turn Close into Cancel, and show a bar counting
the chart art fetched, "Fetching chart art — {done} of {total}", then "Rendering…" while the image is drawn. When the
image is made the browser MUST save it under the file name the dialog shows, and the dialog MUST stay open and
editable. Cancel MUST stop the download, save no file and return the dialog to editable; closing the dialog any other
way while a download runs MUST cancel it too.

#### Scenario: cancelling mid-fetch
- **GIVEN** PlayerOne's download reads "Fetching chart art — 8 of 61"
- **WHEN** they press Cancel
- **THEN** no file is saved
- **AND** the switches are usable again and the button reads Close

### Requirement: DLIMG-008 What a chart card wears
Each chart on the image MUST show its jacket and wear what the switches allow, as the table says; a mark with nothing
to show MUST be left off. When any card carries a song name, every card MUST keep room for one, and the same for
skills.

| Switch | What the card wears |
|---|---|
| Song Names | the song's name in a band under the jacket, cut short with "…" when it does not fit |
| Letter grades | the grade of the player's best score (see PSCALC-002) in the mix's own art, its broken form for a broken best |
| Plates | the plate of the player's best, beside the grade or in its place |
| Scores | the player's best as a whole number grouped in thousands at the jacket's bottom left, a broken best muted; with Include broken runs off, a broken best's score is left off |
| PUMBILITY, Expected gains off | the chart's current PUMBILITY value for the player's best, to two decimals, at the bottom right, in the mix's primary color; nothing when it is zero or there is no score |
| PUMBILITY, Expected gains on | "+" and the projected gain, rounded as gains are (see RATING-015), in the mix's gold, with the expected grade beside it; nothing where the chart has no gain |
| Skills | the Core Skills the chart's card shows on its page (see SKILLS-001) in a band below the name, each in its family's color, as many as fit the card; none while a tier list is ranked by Chabala |

#### Scenario: a broken best with broken runs left out
- **GIVEN** PlayerOne's best on a chart is a broken 921,540, with Letter grades and Scores on and Include broken runs off
- **WHEN** they download the image
- **THEN** that chart's card shows no score
- **AND** its grade shows in its broken form

### Requirement: DLIMG-009 One border per card, the most specific claim first
Each card MUST wear at most one border, from the first boundary in the table that is on and true of the chart; a chart
no switched-on boundary claims MUST wear none. Gold is the mix's rarity gold. A Perfect Game MUST glow only under a
color mode, never under a plain Pass.

| Order | Boundary | Border |
|---|---|---|
| 1 | To Do, the chart is on the player's To Do list | dashed, info blue |
| 2 | Top 50 PUMBILITY, the chart is in the player's top 50 combined | solid, gold |
| 3 | Top 50 PUMBILITY, the chart is in the player's top 50 of its own type | dotted, gold |
| 4 | Pass, the player's best is not broken, with Color by letter grade and a score | solid, the grade's color; a Perfect Game glows |
| 5 | Pass, with Color by plate and a plate | solid, the plate's color; a Perfect Game glows |
| 6 | Pass, otherwise | solid, success green |
| 7 | Passed in other mixes, the chart was passed on another mix | dashed, success green |
| 8 | Broken with score, the player's best is broken | dotted, muted grey |

#### Scenario: To Do wins
- **GIVEN** a chart PlayerOne has passed and put on To Do, with To Do and Pass on
- **WHEN** they download the image
- **THEN** that chart wears the dashed info-blue border

#### Scenario: a plain Perfect Game
- **GIVEN** PlayerOne holds a Perfect Game on a chart, with Pass on and neither color mode
- **WHEN** they download the image
- **THEN** that chart wears a solid green border with no glow

### Requirement: DLIMG-010 The legend explains exactly the boundaries switched on
The image MUST print a legend after the last section with one entry, a swatch in the border's style and color, for
each boundary on in the remembered choices, whether or not the surface offers its switch (see DLIMG-002), in the order
To Do, Pass, Passed in other mixes, Broken with score, Top 50; a color mode
MUST replace the Pass entry with one entry, "Pass — colored by letter grade · PG glows" or "Pass — colored by plate ·
PG glows", and Top 50 PUMBILITY MUST add two, "Top 50 — this chart's type" and "Top 50 — combined". With no boundary
on, and on a tier list downloaded by a visitor who is not signed in, the image MUST print no legend.

#### Scenario: Pass by plate and Broken with score
- **GIVEN** PlayerOne has Pass with Color by plate and Broken with score on, and every other boundary off
- **WHEN** they download the image
- **THEN** the legend reads "Pass — colored by plate · PG glows" then "Broken with score"

#### Scenario: a remembered switch the surface hides
- **GIVEN** PlayerOne turned Top 50 PUMBILITY on in the dialog on a Doubles tier list
- **WHEN** they download the Phoenix 2 co-op ×2 tier list, whose dialog offers no Top 50 PUMBILITY
- **THEN** the legend still carries "Top 50 — this chart's type" and "Top 50 — combined"

### Requirement: DLIMG-011 How the image is laid out
The image MUST be a PNG 1,000 pixels wide in the mix's colors: a header with the title, the line under it and, when
there is one, the byline in a box at the right; then each section, named in its own color, its charts six to a row in
the list's order; then the legend; then a footer with the address of the page the picture came from and a QR code of
that address. A title too long for its room MUST shrink before it is cut short with "…", and never run under the
byline. A tier list's header MUST carry the folder's difficulty bubble and its cards none; every other surface's cards
MUST each carry their own, with its glow (see HMLIST-010), except a chart the page shows with no bubble art. All of its
text MUST be drawn whichever fonts the server has.

#### Scenario: a section of thirteen charts
- **GIVEN** a tier list section holds thirteen charts
- **WHEN** a visitor downloads the image
- **THEN** that section takes three rows on the image, six, six and one

#### Scenario: a server without fonts
- **GIVEN** the site runs on a server that has no fonts of its own
- **WHEN** a visitor downloads the image
- **THEN** its title, its sections' names and its address are there to read

### Requirement: DLIMG-012 Art that cannot be fetched is left out
A jacket, grade, plate or bubble the image cannot fetch MUST be left blank and the rest of the image still made, and a
piece that failed once MUST stay blank on every later image until the site restarts. A fetch that runs out of time
MUST end the download as Cancel does (see DLIMG-007), with no file saved and no message.

#### Scenario: a missing jacket
- **GIVEN** one chart's jacket cannot be fetched
- **WHEN** a visitor downloads the tier list
- **THEN** the image is saved with that card's jacket blank

### Requirement: DLIMG-013 The tier list's picture names its view
A tier list's image MUST hold the sections the page shows, each with the charts the page lists, a section
left with none being dropped. Its header, link and file MUST read as the table says, where {folder} is the folder's
name and level ("Singles 20", or "CoOp ×{level}"), {lens} the Ranked-by name ("Pass Difficulty", "Score Difficulty",
"Community Rating", and otherwise `PUMBILITY`, `Chabala` or `PG`), {tag} the player's game tag, or their name when they
have none, and the date the day, in UTC, on which the page was opened, as yyyy-MM-dd.

| View | Title | Line under it | Byline |
|---|---|---|---|
| Community or Personalized | "{folder} — {lens}" | "{mix} · {date}" | "Personalized for {tag}" while personalized, else "Crowd sourced" |
| My Scores | "{folder} — {tag}'s Scores by {grouping}" | "Shown Difficulty: {lens} · {mix} · {date}", the personalized reading when the Shown Difficulty picker chose one | none |
| Speed | "{folder} — Speed" | "Shown Difficulty: {lens} · {mix} · {date}" | none |

| Part | Reads |
|---|---|
| link | the address of `/TierLists/{folder}/{level}`, the folder as `Single`, `Double` or `CoOp` |
| file name | `TierList_{mix}_{type}{level}_{subject}_{date}.png`: the mix's `name` as `GET api/v2/mixes` lists it (see CATALOG-003), the chart type on that mix, and the subject: the lens's key under Community or Personalized (`Pass`, `Score`, `PUMBILITY`, `Chabala`, `PG`, `Community`), prefixed `Personalized` while personalized; `Speed`; or `ScoresBy` and the grouping with its spaces dropped |

#### Scenario: a personalized Score list
- **GIVEN** PlayerOne, game tag PLAYERONE, views the Phoenix 2 Singles 20 tier list personalized by Score on 2026-11-27
- **WHEN** they download it
- **THEN** the title reads "Singles 20 — Score Difficulty" and the byline "Personalized for PLAYERONE"
- **AND** the file is `TierList_Phoenix2_Single20_PersonalizedScore_2026-11-27.png`

### Requirement: DLIMG-014 What a tier list's picture knows about the player
On a tier list, a signed-in player's cards MUST be drawn from their best score on each chart in the mix in view, their
To Do list (see CHARTS-021), and, only when a switch asks for it, the reads below; a visitor who is not signed in MUST
get cards with none of it.

| Switch | What it reads | Where |
|---|---|---|
| Passed in other mixes | the charts the player passed on another mix | any mix but a legacy one |
| Top 50 PUMBILITY | the player's top 50 of the folder's type and their top 50 combined, on the mix in view | a non-co-op folder on a mix with PUMBILITY |
| Expected gains | the player's projected PUMBILITY gain and expected score on each chart of the folder's type | the same |

#### Scenario: an anonymous download
- **GIVEN** a visitor who is not signed in is on the Phoenix Doubles 20 tier list
- **WHEN** they download it
- **THEN** no card carries a grade, plate, score or border

### Requirement: DLIMG-015 The PUMBILITY lists' pictures say what the list says
On `/Pumbility`, `/Pumbility/Breakdown` and `/Pumbility/Hardmode` the image MUST hold the list's sections in the
list's order and colors, folded sections included, and a section with no chart MUST be dropped; a list with no chart
MUST save no file. Each card MUST be drawn from the list's own row, as the table says, and Top 50 PUMBILITY MUST read
the player's top 50 combined and their top 50 of each chart type the list holds.

| List | To Do | Passed in other mixes | PUMBILITY value | Expected gains |
|---|---|---|---|---|
| The Play list on `/Pumbility` | the player's To Do list | a Phoenix 1 row carried onto the list | worked out from the row's score | the row's gain, only where it pays, with its projected score |
| The top 50 on `/Pumbility/Breakdown` | the player's To Do list | never | the value the page prints | none |
| "Your Hardmode pool" | never | never | the value the page prints | none |

#### Scenario: a Breakdown card's value
- **GIVEN** PlayerOne's top 50 lists a chart worth 412.37 with PUMBILITY on and Expected gains off
- **WHEN** they download it
- **THEN** that chart's card reads 412.37 at the bottom right

### Requirement: DLIMG-016 A March of Murlocs session's picture
On a March of Murlocs session the image MUST be drawn as if To Do, Passed in other mixes, Top 50 PUMBILITY and Expected
gains were off, whatever is remembered, without changing what is remembered. Its PUMBILITY switch, labelled "Session
points", MUST print each chart's session points (see MOM-011), whole, in the mix's primary color, and each card's grade,
plate, score and borders MUST come from the session's own play of the chart; Skills MUST add no chips there.

#### Scenario: Session points on
- **GIVEN** a session's first chart earned 1,240 session points and "Session points" is on
- **WHEN** a viewer downloads its image
- **THEN** that chart's card reads 1,240 at the bottom right
