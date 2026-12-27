---
prefix: THEME
---
# Themes - each mix's look, Site colors, and the colors that carry meaning

## Purpose

Every page wears a theme: the colors of its ground, app bar, menus, buttons and links, the color its graphs draw
Singles and Doubles in, and the hues of its rarity scale. Five mixes have a theme of their own and every other mix
wears Phoenix's, so switching the mix in view - from the mix pill in the app bar (see CURMIX-003) - changes the site's
colors along with its content. A signed-in player can pin one theme for every mix with Site colors on `/Account`. On
top of the theme sit the colors that carry meaning - rarity, difficulty, plates and grades, chart types, judgments,
lifebar zones and the rest - which keep their meaning in every theme, so a red Miss or a gold plate reads the same
whichever mix is in view. How a player's own score is painted against their chosen peers is not described here (see
PEERS-014).

## Requirements

### Requirement: THEME-001 Five mixes wear their own theme, every other mix wears Phoenix's
XX, Phoenix, Phoenix 2, Rise and Rise Arcade MUST each wear a theme of their own, as the table says, and
every other mix MUST wear Phoenix's theme. Every theme MUST be dark, whatever the device's own light or
dark preference, and MUST set its headings in the same condensed display face, with Korean and Japanese
characters falling back to the system's own Korean or Japanese face. A page in Japanese (see LANG-009) MUST draw
its headings and its text in a Japanese face, also on a system that has a Korean one.

| Mix | Its theme | Singles and Doubles in its graphs |
|---|---|---|
| XX | violet ground, hot magenta with cyan neon and yellow accents | magenta and blue |
| Phoenix | deep blue ground, sky blue with orange and gold accents | orange and blue |
| Phoenix 2 | near-black green ground, acid green with teal and magenta accents | magenta and cyan |
| Rise | ink-navy ground, Rise yellow with hot pink and cyan accents | red and blue |
| Rise Arcade | midnight-blue ground, aqua with Rise yellow and lavender accents | red and green |
| any other mix (Prime 2, Fiesta, The Premiere and the rest) | Phoenix's theme | Phoenix's |

#### Scenario: an older mix in view
- **GIVEN** a visitor's mix in view is Prime 2
- **WHEN** they open `/Charts`
- **THEN** the page wears Phoenix's deep blue and sky blue theme

#### Scenario: Rise in view
- **GIVEN** a visitor's mix in view is Rise
- **WHEN** they open `/Charts`
- **THEN** the page wears the Rise yellow theme, not Phoenix's

#### Scenario: a Japanese page on a system with both faces
- **GIVEN** a visitor's computer has a Korean and a Japanese face, and their page is in 日本語
- **WHEN** they open `/Charts`
- **THEN** the kana and kanji of its headings and its text are drawn in the Japanese face

### Requirement: THEME-002 The theme follows the mix in view
Unless Site colors pins one (see THEME-003), a page MUST wear the theme of the mix in view (see CURMIX-005), read when
the page loads - also on a page that shows another mix's content (see CURMIX-007) - and a visitor who is not signed in
MUST always wear it; the Phoenix recap's deck (see RECAP-006) and a recap (see DECK-016) alone wear colors of their
own whatever the theme. Switching the mix reloads the page, and the reloaded page MUST wear the new mix's theme.

#### Scenario: switching from Phoenix to Phoenix 2
- **GIVEN** a visitor is reading `/TierLists` with Phoenix in view
- **WHEN** they pick Phoenix 2 from the mix pill
- **THEN** `/TierLists` reloads in the Phoenix 2 theme

### Requirement: THEME-003 Site colors pins one theme for every mix
A signed-in player's Site colors setting on `/Account` MUST offer "Match Current Mix", first and chosen until the
player picks another, followed by XX, Phoenix, Phoenix 2, Rise and Rise Arcade, each drawn as a small page in its own
theme. Picking a mix MUST save the choice with the account (see ACCOUNT-014) and dress `/Account` in that theme at
once, and from then on every page the player loads MUST wear it whatever mix is in view; picking "Match Current Mix"
MUST return the theme to the mix in view. A saved choice that is not one of the five mixes MUST be read as "Match
Current Mix". Site colors changes only the colors: the mix every page shows MUST stay the mix in view.

#### Scenario: pinning the XX theme
- **GIVEN** PlayerOne is signed in with Phoenix 2 in view and Site colors on "Match Current Mix"
- **WHEN** they pick XX in Site colors
- **THEN** `/Account` turns to the XX theme

#### Scenario: a pinned theme leaves the content alone
- **GIVEN** PlayerOne's Site colors is XX and Phoenix 2 is in view
- **WHEN** they open `/TierLists`
- **THEN** the page wears the XX theme
- **AND** it shows Phoenix 2's tier lists

#### Scenario: a pinned theme survives a mix switch
- **GIVEN** PlayerTwo's Site colors is Phoenix
- **WHEN** they switch the mix in view to Rise
- **THEN** the reloaded page shows Rise's content in Phoenix's theme

### Requirement: THEME-004 The Welcome page and account setup choose their own theme
The Welcome page (`/Welcome`, also at `/Login`) MUST always wear the Phoenix 2 theme, and on its list of mixes
each of the five themed mixes MUST be outlined and lettered in its own theme's main color while every other mix
carries no color of its own. `/Setup` MUST draw its colors from the mix chosen on it - the mix saved on the
player's account when it is one of the five, Phoenix 2 otherwise - and picking another of the five there MUST
repaint them at once, without a reload. Only the background's glow lags: it keeps the theme the page was loaded
in until a mix is picked, and after Rise or Rise Arcade has been picked, a later pick can leave that mix's glow in
place until the next page load.

#### Scenario: picking a mix during setup
- **GIVEN** PlayerThree is on `/Setup` with Phoenix 2 chosen
- **WHEN** they pick Phoenix
- **THEN** the page turns to Phoenix's colors without reloading
- **AND** it says "Mix set to Phoenix"

### Requirement: THEME-005 Alerts read the same in every theme
Error, success and warning colors MUST be the same in every theme: a red error, a green success and an
amber warning, the success and warning colors carrying dark text.

#### Scenario: a success message on two themes
- **GIVEN** PlayerFour sees a success message once with XX in view and once with Rise in view
- **WHEN** the message appears
- **THEN** it is the same green with dark text both times

### Requirement: THEME-006 The rarity scale ranks against the field
A standing against a field - a percentile, where 1 is the top of the field - MUST be colored on the rarity scale's six
bands, as the table says. Each theme MUST tune the bands' hues, but never their order or cutoffs, and a band MUST NOT
be red in any theme. Where a title's rarity, or a tier list folder's Score in Folder and Passes in Folder (see
FSTATS-003, FSTATS-004), is shown, Gold, Sapphire and Prism MUST also glow, each more strongly than the band below it,
and Prism MUST be bold, so the bands read in order whatever the hue.

| Band | Percentile | Its color | Glow, where the scale glows |
|---|---|---|---|
| Common | below 0.25 | grey | none |
| Silver | 0.25 to below 0.50 | silver | none |
| Emerald | 0.50 to below 0.75 | green | none |
| Gold | 0.75 to below 0.90 | gold | a soft glow |
| Sapphire | 0.90 to below 0.99 | blue | a stronger glow |
| Prism | 0.99 and above | a pale tint | the strongest glow, and bold |

#### Scenario: a standing at the band's floor
- **GIVEN** PlayerFive's standing on a chart's leaderboard is exactly 0.90
- **WHEN** the leaderboard shows it
- **THEN** it is colored Sapphire

### Requirement: THEME-007 A place on a board is colored by its share of the field
A printed place on a board - the weekly and Daily Step boards, their monthly standings, the PIU Scores Leaderboards
(see BOARDS-003) and a chart's leaderboard (see CHARTLB-008) - MUST be colored on the rarity scale (see THEME-006) by
the share of the field at or below it: (field size - place + 1) / field size. First place MUST be Prism on a board of
any size, tied rows sharing a place MUST share a color, and a place outside the field or on an empty board MUST be
Common.

#### Scenario: fifth of twenty
- **GIVEN** a board holds 20 entries
- **WHEN** the board prints place 5
- **THEN** its share is 16 / 20 = 0.80
- **AND** it is colored Gold

#### Scenario: a lone entry
- **GIVEN** a board holds one entry
- **WHEN** the board prints place 1
- **THEN** it is colored Prism

### Requirement: THEME-008 A community leaderboard colors each rating against its own members
On a community's leaderboard, each rating column MUST be colored on the rarity scale (see THEME-006) by
the share of the members' ratings in that column at or below it, leaving zero ratings out of the field,
and a zero rating MUST be Common.

#### Scenario: an unrated member
- **GIVEN** a community's members have Singles ratings of 0, 0, 10, 20 and 30
- **WHEN** the leaderboard shows the member rated 20
- **THEN** their share is 2 / 3, about 0.67
- **AND** the rating is colored Emerald, while both zero ratings are Common

### Requirement: THEME-009 Difficulty colors run green to red in every theme
A chart's place on a difficulty tier list (see TIERS-006) MUST be colored as the table says, the same in every theme.
The difficulty colors MUST NOT be drawn from the rarity scale, nor the rarity scale from them.

| Tier | Its color |
|---|---|
| Overrated | cyan |
| Very Easy | green |
| Easy | yellow-green |
| Medium | yellow |
| Hard | orange |
| Very Hard | red |
| Underrated | purple |
| a chart with no rating | grey |

#### Scenario: the same tier on two themes
- **GIVEN** a chart is Very Hard on its folder's tier list
- **WHEN** a visitor views the list once in the Phoenix theme and once in the Rise theme
- **THEN** the chart's tier is the same red both times

### Requirement: THEME-010 PUMBILITY's tiers and value bands are colored on the rarity scale
Wherever charts are grouped into PUMBILITY's seven tiers - the PUMBILITY tier lists (see PMBTL-004), the Prevalence
tiers of the PUMBILITY Play page (see PMBPLAY-017) and Suggested Charts' PUMBILITY tiers - or into the value bands of
a top 50 (see PMBBRK-017) - PUMBILITY Breakdown's and the Rankings' top charts - each group MUST be colored on the
rarity scale (see THEME-006) rather than the difficulty colors, as the table says, so none of them is ever red.

| Tier | Value band | Its color |
|---|---|---|
| Staple | Highest | Prism |
| Strong | Very High | Sapphire |
| Solid | High | Gold |
| Average | Average | Emerald |
| Modest | Low | Silver |
| Slim | Very Low | Common |
| Poor | Lowest | the difficulty colors' grey for a chart with no rating |
| Not in anyone's PUMBILITY | Not Recorded | the same grey |

#### Scenario: a Staple chart
- **GIVEN** a chart is a Staple on the Phoenix 2 PUMBILITY tier list
- **WHEN** the list shows it
- **THEN** its tier wears the Prism color, not a difficulty color

### Requirement: THEME-011 Plates and letter grades wear the plate metals
Each plate MUST wear its own color, two shades of each of four metals, and each letter grade MUST wear the color of
the plate the table pairs it with (the grades and plates each mix hands out: see PSCALC-003, PSCALC-004), the same in
every theme. A grade below A MUST be green, a chart with no plate (unplayed) MUST be purple, and a grade that is not
on the ladder MUST be grey.

| Metal | Plate | Letter grades in its color |
|---|---|---|
| ice blue | Perfect Game | SSS+ |
| ice blue | Ultimate Game | SSS |
| gold | Extreme Game | SS+, SS |
| gold | Superb Game | S+, S |
| silver | Marvelous Game | AAA+ |
| silver | Talented Game | AAA |
| copper | Fair Game | AA+, AA |
| copper | Rough Game | A+, A |
| green | - | B, C, D, F |

#### Scenario: an AAA+ on the By-Level Breakdown
- **GIVEN** PlayerSix's scores include grades AAA+ and SS
- **WHEN** their By-Level Breakdown draws its grade bars
- **THEN** the AAA+ bar is silver
- **AND** the SS bar is gold

### Requirement: THEME-012 Chart types wear the game's ball colors
Where a surface colors a chart by its type - Single, Double or Co-Op - it MUST use the game's difficulty
ball colors, the same in every theme: Single red, Double green, Co-Op gold; Half-Double and every other
Double type MUST read as a Double. This is apart from each theme's own Singles and Doubles colors, which
color the Singles and Doubles lines and numbers of a player's graphs and standings (see THEME-001).

#### Scenario: a type band on the By-Level Breakdown
- **GIVEN** PlayerSeven's By-Level Breakdown shows a band for their Doubles
- **WHEN** the graph draws it
- **THEN** the band is green, in the Phoenix 2 theme and the XX theme alike

### Requirement: THEME-013 Judgments and lifebar zones keep the game's colors
Judgments MUST be colored as the game colors them, the same in every theme: Perfect ice blue, Great green, Good amber,
Bad violet and Miss red. The lifebar (see LIFECALC-001) MUST be painted as a seven-color rainbow across the visible
bar - red, orange, yellow, green, cyan, blue and violet, placed at 0, 17, 33, 52, 70, 85 and 100 percent so a low bar
reads plainly red - and life above the visible bar MUST be a cool steel blue that belongs to no rainbow stop; danger
on the lifebar MUST wear the Miss red. All of these MUST be the same in every theme.

#### Scenario: a play's judgments
- **GIVEN** a play has 3 Misses
- **WHEN** its judgment counts are shown with Rise Arcade in view
- **THEN** the Miss count is red, as it is in every theme

### Requirement: THEME-014 Older mixes' difficulty chips wear the classic slot colors
A chart drawn as a lettered difficulty chip rather than a ball - an older mix's slot chart (see CATALOG-006), a
Half-Double with no ball on its mix, an older mix's co-op with a real difficulty - MUST be outlined and lettered in
its slot's classic song-wheel color, the same in every theme, as the table says. These colors MUST NOT be the
difficulty colors (see THEME-009), because an older mix's levels are on a different scale.

| Slot | Its color |
|---|---|
| Easy | yellow |
| Normal, Another Normal | blue |
| Hard, Another Hard | orange |
| Crazy, Another Crazy | red |
| Freestyle, Another Freestyle | green |
| Nightmare, Another Nightmare | purple |
| Practice | grey |
| Another | cyan |
| a chip with no slot (Half-Double, an older co-op) | blue-grey |

#### Scenario: an Another Crazy chart
- **GIVEN** a chart on The Premiere 2 is Another Crazy 7
- **WHEN** it is shown on a chart list
- **THEN** its chip is red, like a Crazy chart's

### Requirement: THEME-015 Speed bands run cool to hot
A chart's Speed band (see SPEED-003) MUST be colored from slowest to fastest violet, blue, green, orange and red, the
same in every theme, and the Speed colors MUST NOT be the difficulty colors. Where a chart's skill chips name its
speed, a slow chip MUST be violet, a middling one green and a fast one red.

#### Scenario: the fastest band
- **GIVEN** a chart sits in its folder's fastest Speed band
- **WHEN** a tier list grouped by Speed shows it
- **THEN** its band is red

### Requirement: THEME-016 Skill chips wear their family's color
A skill chip MUST wear its family's color (see SKILLS-023), the same in every theme: brackets blue, twists orange,
stamina and runs red, tech purple and doubles tech green - filled, with bold white lettering, for one of a chart's
Core Skills (see SKILLS-016), and as a tint for one of its Features (see SKILLS-017). A spike chip MUST be filled
orange with bold white lettering, and a chip about how a chart uses the pad MUST be cyan-tinted.

#### Scenario: a twist chip
- **GIVEN** a chart's skill chips include one from the twists family
- **WHEN** its chart card shows its chips
- **THEN** that chip is tinted orange, in every theme

### Requirement: THEME-017 The Hardmode mark and the difficulty glow are one color each
Every surface that marks a chart or a number as Hardmode (see HMLIST-001) MUST use one bright red, and the most-held
end of the difficulty glow (see HMLIST-010) MUST be one mint green; both MUST be the same in every theme.

#### Scenario: Hardmode on two themes
- **GIVEN** a chart is in the week's Hardmode charts
- **WHEN** its Hardmode mark is shown once in the Phoenix 2 theme and once in the Phoenix theme
- **THEN** it is the same red both times

### Requirement: THEME-018 Playstyle archetypes wear the grade metals
A player's playstyle archetype (see RATING-014) MUST wear a metal from the plate ladder (see THEME-011), the same in
every theme: Pass Pusher copper, Pass Refiner silver, Balanced Player gold, Competitive the Ultimate Game ice blue and
Perfectionist the Perfect Game ice blue.

#### Scenario: a Pass Refiner
- **GIVEN** PlayerEight's archetype is Pass Refiner
- **WHEN** their archetype chip is shown
- **THEN** it is silver

### Requirement: THEME-019 The step chart keeps one set of colors
The step chart MUST use the same colors in every theme, as the table says, for each of its two ways of
coloring arrows and for the marks on its rail.

| Colored by | Colors |
|---|---|
| panel | upper diagonals red, lower diagonals blue, center yellow |
| foot | left teal, right pink |
| the rail's marks | where a run lost its life, the Miss red; a walk-off, amber; a proven pass, lavender; the viewer's own broken runs, yellow |

#### Scenario: foot colors
- **GIVEN** a step chart is colored by foot
- **WHEN** it draws a note for the left foot
- **THEN** the arrow is teal, in every theme

### Requirement: THEME-020 Sign-in brand marks keep their brands' colors
The Discord, Google and PIUGAME sign-in marks MUST wear their brands' own colors - Discord blurple, Google
blue and PIUGAME red - the same in every theme.

#### Scenario: the Welcome page's sign-in buttons
- **GIVEN** a visitor opens `/Welcome`
- **WHEN** the sign-in buttons are shown
- **THEN** the Discord mark is blurple and the PIUGAME mark red
