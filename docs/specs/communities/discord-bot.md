---
prefix: BOT
claims:
  jobs: [check-discord-gateway]
  discord: [/piu calc, /piu chart, /piu suggest]
---
# The PIU Scores bot - /piu commands, how posts render, and the gateway watchdog

## Purpose

The PIU Scores bot lives in Discord servers that add it from the Communities directory (see CMTY-016). It answers one
command, `/piu`, whose subcommands calculate a Phoenix score from a result screen, look up a chart, draw random
charts, suggest charts to a linked player, register a channel for feeds and hand out community title roles; it also
posts every feed and community card PIU Scores sends to Discord. This spec says when the bot runs, which `/piu`
commands exist, who may run each and who sees the reply, the language a reply is written in, what `/piu calc`,
`/piu chart` and `/piu suggest` answer, how every post and reply renders, and how a dead connection to Discord is
replaced. The feeds and their registration commands (see FEEDS-001), the title roles (see ROLES-001), the random draws
and the session cards (see CARD-001) have their own specs. Discord carries the commands, the servers, their
permissions and the messages; its behavior is not described here, only what PIU Scores reads from it, sends to it and
does when it fails.

## Requirements

### Requirement: BOT-001 The bot runs where its token is set
Where the bot's token is set (`Discord:BotToken`), the bot MUST connect to Discord when the site starts and MUST
publish its commands (see BOT-003), answer them (see BOT-005) and send every post PIU Scores makes to Discord until
the site stops.

#### Scenario: a site with the bot
- **GIVEN** the bot's token is set (`Discord:BotToken`)
- **WHEN** the site starts
- **THEN** the bot connects to Discord
- **AND** `/piu` is offered in every server that has added the bot

### Requirement: BOT-002 The bot is off where its token is not set
Where the bot's token is not set (`Discord:BotToken`), the bot MUST NOT connect, MUST NOT publish or answer any
command and MUST NOT send any post, and the rest of the site MUST start and run without it.

#### Scenario: a site without the bot
- **GIVEN** the bot's token is not set (`Discord:BotToken`)
- **WHEN** a Weekly Charts board rotates
- **THEN** the site keeps running
- **AND** nothing is posted to Discord

### Requirement: BOT-003 One command, `/piu`, published once a run
The bot MUST publish exactly one command, `/piu`, as the whole of its commands, replacing any other command it had in
Discord. It MUST publish once a run, the first time its connection comes up; a publish that fails MUST be tried again
the next time the connection comes up, and a later connection in the same run MUST NOT publish again.

#### Scenario: a failed publish
- **GIVEN** the site started and Discord refused the bot's first publish of `/piu`
- **WHEN** the bot's connection to Discord comes up again
- **THEN** `/piu` is published again

### Requirement: BOT-004 The `/piu` commands, who may run them and who sees the reply
`/piu` MUST offer the subcommands in the table, each stated by the spec it names. Each MUST answer only the people
the table allows, and MUST answer everyone else with the refusal its own spec states. Where the table says
"only the invoker", the reply MUST be seen by the person who ran it alone; where it says "the channel", everyone in
the channel MUST see it. A player's Discord account is linked when it is one of their PIU Scores sign-in methods (see
SIGNMETH-005).

| Command | Stated by | Who may run it | Who sees the reply |
|---|---|---|---|
| `/piu calc` | this spec (BOT-010, BOT-011) | anyone | the channel |
| `/piu chart` | this spec (BOT-012 to BOT-014) | anyone | the channel |
| `/piu suggest` | this spec (BOT-015, BOT-016) | a player whose Discord account is linked | only the invoker |
| `/piu random` | RANDAPI-009 to RANDAPI-012 | anyone; with its `preset` option, a player whose Discord account is linked | the channel |
| `/piu register community`, `/piu register weekly`, `/piu register daily`, `/piu register official` | the Discord feeds spec | anyone with Discord's Manage Channels permission in the channel | only the invoker |
| `/piu unregister` | the Discord feeds spec | anyone with Discord's Manage Channels permission in the channel | only the invoker |
| `/piu feeds` | the Discord feeds spec | anyone | only the invoker |
| `/piu link-server` | ROLES-001 | anyone with Discord's Manage Server permission in the server whose linked account may manage the community's Discord roles | only the invoker |
| `/piu roles off`, `/piu roles on` | ROLES-020, ROLES-021 | a player whose Discord account is linked, in a server that hands out title roles | only the invoker |

#### Scenario: a suggestion is private
- **GIVEN** PlayerOne's Discord account is linked to PIU Scores
- **WHEN** PlayerOne runs `/piu suggest` in a busy channel
- **THEN** only PlayerOne sees the reply

### Requirement: BOT-005 Every command is answered once
The bot MUST answer each run of a `/piu` command exactly once, in the visibility BOT-004 gives it, with a card or with
text, and the table's cases MUST answer as it says, in the same visibility.

| Case | Reply |
|---|---|
| a path under `/piu` that no subcommand answers | "That command isn't available yet." in the reply's language (see BOT-007) |
| the command fails while it is being answered | "Something went wrong running that command." in English |
| a command other than `/piu` | no reply |

#### Scenario: a chart lookup that breaks
- **GIVEN** the chart catalog cannot be read
- **WHEN** a player runs `/piu chart` for Ugly Dee
- **THEN** the channel sees "Something went wrong running that command."

### Requirement: BOT-006 What PIU Scores reads from a command
PIU Scores MUST read a `/piu` command and a request for an option's choices from Discord as the table says, and MUST
read nothing else from them.

| Discord sends | PIU Scores reads it as |
|---|---|
| the command name | `piu` only; any other name is not answered |
| the subcommand group and subcommand | the command run, as BOT-004 names it |
| each option and its value | the option by name in any letter case, its value as text, a number written with a dot for its decimals |
| the channel | the channel the reply, and any registration, is for |
| the server | the server the command ran in; none when it ran outside a server |
| the invoker's Discord account | the PIU Scores account it is linked to, or none |
| the invoker's permissions | Manage Channels in the channel; Manage Server in the server; neither outside a server |
| the language of the invoker's Discord | the reply's language (see BOT-007) |
| for a choices request, the option being typed, what has been typed and the options already filled | the choices to offer (see BOT-008) |

#### Scenario: a decimal option
- **GIVEN** a player runs `/piu calc` with 62.1 for `calories`
- **WHEN** PIU Scores reads the command
- **THEN** it reads 62.1 calories, whatever language the server runs in

### Requirement: BOT-007 The language a reply is written in
A reply to a `/piu` command MUST be written in the invoker's saved Language when their Discord account is linked and
the account has one (see LANG-012); otherwise in the closest of the nine languages (see LANG-001) to the language
their Discord is set to, as the table reads it; otherwise in English. Numbers written into a reply's text MUST follow
that language's format, the percentages of `/piu calc` excepted (see BOT-011). The texts below MUST read in English
whatever the language, and song, chart, artist, community, player and mix names MUST read as written.

| Discord's language | Read as |
|---|---|
| exactly one of the nine languages' codes | that language |
| any other English | English |
| Spanish (Latin America) | Español (México) |
| any other Spanish | Español (España) |
| any other Portuguese | Português |
| any other Korean, Japanese, French or Italian | that language |
| anything else | no language, so English |

| Always in English |
|---|
| "Something went wrong running that command." |
| the reply that tells an unlinked player to link their Discord account (see BOT-015) |
| `/piu calc`'s line about the next letter (see BOT-011) |

#### Scenario: a player on Automatic
- **GIVEN** PlayerTwo's Discord account is linked, their Language is Automatic, and their Discord is set to Spanish (Latin America)
- **WHEN** PlayerTwo runs `/piu chart` with no song name
- **THEN** the reply is in Español (México)

#### Scenario: a German Discord
- **GIVEN** PlayerThree has no linked account and their Discord is set to German
- **WHEN** PlayerThree runs `/piu chart` with no song name
- **THEN** the reply reads "Give a song name."

### Requirement: BOT-008 Choices offered while an option is typed
While a player types into an option that offers choices, the bot MUST offer at most 25, as the option's spec states,
and a request whose choices cannot be worked out MUST be answered with none.

| Option | Choices stated by |
|---|---|
| `song` on `/piu chart` | BOT-012 |
| `preset` on `/piu random` | RANDAPI-012 |
| `name` on `/piu register community`, `feed` on `/piu unregister` | the Discord feeds spec |
| `community` on `/piu link-server` | ROLES-003 |

#### Scenario: a lookup that fails
- **GIVEN** the chart catalog cannot be read
- **WHEN** a player types "ugly" into `/piu chart`'s `song` option
- **THEN** no choices are offered

### Requirement: BOT-009 The command help follows the reader's Discord
The descriptions of `/piu`, its subcommands and their options, and the names of the options' choices, MUST
be published in each language of the table that has a translation for them, so each reader's Discord shows them in
its own language where the table carries it and in English otherwise. Mix choices and language choices MUST read the
same in every language.

| The nine languages | Carried to Discord |
|---|---|
| Español (España), Português, 한국어, 日本語, Français, Italiano | yes |
| English | the descriptions themselves |
| Español (México), Murloc | no; their readers see English |

#### Scenario: a Korean Discord
- **GIVEN** a player's Discord is set to Korean
- **WHEN** they open the list of `/piu` subcommands
- **THEN** every subcommand's description is in Korean

### Requirement: BOT-010 `/piu calc` takes a result screen
`/piu calc` MUST take `perfects`, `greats`, `goods`, `bads`, `misses` and `combo`, each a required whole number of 0
or more, and an optional `calories`, a number of 0 or more that may carry decimals. When the notes (the five
judgment counts added up) are 0 or 10,000 or more, or `combo` is above them, the reply MUST be "That scoring
configuration is invalid." and nothing else.

#### Scenario: more combo than notes
- **GIVEN** a player enters 10 Perfects, no other judgments and a combo of 999
- **WHEN** they run `/piu calc`
- **THEN** the channel sees "That scoring configuration is invalid."

### Requirement: BOT-011 What `/piu calc` answers
A valid `/piu calc` MUST answer with text, one line each in the table's order, the score worked out by the Phoenix
score formula (see PSCALC-001) and graded on the Phoenix 2 ladder whatever else is entered (see PSCALC-002). Each
loss MUST be the whole points that judgment cost (see PSCALC-009), and its share MUST be its part of 1,000,000 less
the score, as a percentage to two decimals in the server's own number format, 0.00 when nothing was lost.

| Line | Reads |
|---|---|
| the screen | "{perfects} Perfects, {greats} Greats, {goods} Goods, {bads} Bads, {misses} Misses, {combo} Max Combo" |
| the score | in bold, the score followed in brackets by its letter grade and its plate (see PSCALC-004) as emoji (see BOT-018) |
| the next letter | "This is best grade possible!" at SSS+; otherwise one way to the next letter, found by turning a Great, Good, Bad or Miss into a Perfect one at a time, each picked at random in proportion to how many of each are left, until the grade changes, written "Get a {grade} with" and the counts it changed |
| the losses | "- {points} Lost to Greats ({share}%)", then the same for Goods, Bads, Misses and Combo |
| the arrows | only when `calories` is given: "- {n} Estimated Arrow Presses", n as PSCALC-010 works it out |

#### Scenario: a result screen with calories
- **GIVEN** a player enters 950 Perfects, 40 Greats, 5 Goods, 3 Bads, 2 Misses, a combo of 900 and 62.1 calories
- **WHEN** they run `/piu calc`
- **THEN** the reply's lines run from the screen to the arrows, ending "- 1,000 Estimated Arrow Presses"

### Requirement: BOT-012 `/piu chart` finds a chart as it is typed
`/piu chart` MUST take a required `song` and an optional `mix` of Phoenix, Phoenix 2, Rise or Rise Arcade, Phoenix 2
when none is chosen. While `song` is typed it MUST offer each chart of the mix chosen so far, written "{song}
{difficulty}", whose text holds what has been typed in any letter case (every chart while nothing has), ordered by
song name, then chart type, then level, the first 25; picking one MUST pick that chart.

#### Scenario: typing part of a name
- **GIVEN** Phoenix 2 holds Ugly Dee as S12, S17, S20 and D21, and no other chart whose name holds "ugly d"
- **WHEN** a player types "ugly d" into `song` without choosing a mix
- **THEN** the choices are "Ugly Dee S12", "Ugly Dee S17", "Ugly Dee S20" and "Ugly Dee D21", in that order

#### Scenario: a Rise chart
- **GIVEN** a player has chosen Rise as the `mix`, and Rise holds Ugly Dee as S10, S17 and HD21
- **WHEN** they type "ugly dee" into `song`
- **THEN** the choices are "Ugly Dee S10", "Ugly Dee S17" and "Ugly Dee HD21", in that order

### Requirement: BOT-013 A picked chart answers with its card
When `/piu chart` names a chart picked from its choices and the mix holds it, the reply MUST be a card about that
chart on that mix, with the parts in the table in its order. A part whose facts the chart lacks MUST be left out.

| Part | Shows |
|---|---|
| the header | "{song} — {difficulty}" beside the song's jacket, over "{artist} · {BPM} BPM · {mix}" ("{artist} · {mix}" when the song has no BPM) |
| the difficulty | 📊 "Scoring level **{level}** (listed {listed level})", the scoring level to one decimal (see SCLVL-008), then " · " and "Pass **{tier}**" when the chart holds a tier other than Not Rated on the mix's Pass list (see CTIER-001) |
| the skills | 🎯 the first five badges PIU Center picked for the chart (see PIUC-010), in PIU Center's order, joined by " · ", each written with spaces for underscores and a capital letter starting each word |
| similar charts | "Similar charts", then each one SIMILAR-005 gives the card, as its difficulty bubble, its song name linked to its id address and "— {match}%", the match a whole percentage |
| the footer | the mix's logo and "{mix} · PIU Scores" |
| the button | "Open chart page", to the chart's id address (see CPAGE-005) |

#### Scenario: a chart with no analysis
- **GIVEN** a Phoenix 2 chart that PIU Center has never analyzed
- **WHEN** a player picks it in `/piu chart`
- **THEN** the card has no skills line
- **AND** it still shows the header, the difficulty and the button

### Requirement: BOT-014 A typed song name answers with the song's charts
When `/piu chart`'s `song` is text rather than a picked chart on the mix, the reply MUST be as the table says, the song
being the one whose name is the text in any letter case, else the shortest song name on the mix that holds the text
in any letter case.

| Case | Reply |
|---|---|
| `song` is blank | "Give a song name." |
| no song on the mix matches | "No chart found for "{text}" on {mix}." |
| a song matches | a card headed by the song's name beside its jacket, over "{artist} · {BPM} BPM · {mix}" ("{artist} · {mix}" with no BPM); one line per chart of the song on the mix, ordered by chart type then level, each its difficulty bubble and its difficulty linked to its id address (see CPAGE-005); then "Pick a difficulty from the list for its breakdown and similar charts."; and the footer of BOT-013 |

#### Scenario: part of a name
- **GIVEN** Phoenix 2's only song names holding "jew" are Jewel and Jewelry Box
- **WHEN** a player runs `/piu chart` with the text "jew"
- **THEN** the card lists Jewel's charts

### Requirement: BOT-015 `/piu suggest` needs a linked account
`/piu suggest` MUST answer a player whose Discord account is not linked to PIU Scores with an English line telling
them to sign in to PIU Scores and connect Discord on their Account page, then try again, and MUST suggest nothing.

#### Scenario: an unlinked player
- **GIVEN** PlayerFour's Discord account is linked to no PIU Scores account
- **WHEN** PlayerFour runs `/piu suggest`
- **THEN** only PlayerFour sees the line telling them to connect Discord on their Account page

### Requirement: BOT-016 What `/piu suggest` answers
`/piu suggest` MUST take an optional `goal` of Title Hunt, Score Push, Fill Gaps or Pumbility Push, Title Hunt when none
is chosen; an optional `type` of Singles or Doubles; and an optional `mix` of Phoenix or
Phoenix 2, Phoenix 2 when none is chosen. It MUST answer with the first six suggestions Suggested Charts makes for the
invoker on that mix from the goal's picks in the table, of the chosen `type` when one is chosen, leaving out a chart the mix does not hold, or with
"No suggestions right now — try a different goal, or import more scores first." when there are none. The card MUST be
headed "Suggested for you — {goal}" over "{mix} · based on your scores", list each suggestion beside its song's jacket
as its difficulty bubble, its song name linked to its id address (see CPAGE-005), its video link (see VIDEO-005) and a
small caption with the suggestion's reason, carry the footer of BOT-013, and offer "Open Suggested Charts", to the
site's home page.

| Goal | Picks, on every mix |
|---|---|
| Title Hunt | Title Hunt's picks (see SUGGEST-007, SUGGEST-008), never switched for Pumbility Push's |
| Score Push | Score Push's picks (see SUGGEST-009 to SUGGEST-011) |
| Fill Gaps | Fill Gaps' picks (see SUGGEST-012) |
| Pumbility Push | Pumbility Push's picks (see SUGGEST-013) |

#### Scenario: a player with nothing left to suggest
- **GIVEN** PlayerFive's linked account has no Fill Gaps suggestions on Phoenix 2
- **WHEN** PlayerFive runs `/piu suggest` with the goal Fill Gaps
- **THEN** the reply reads "No suggestions right now — try a different goal, or import more scores first."

### Requirement: BOT-017 How a card renders
Every card PIU Scores sends to Discord, as a post or as a reply, MUST render as one block in the card's accent color,
when it has one, holding its header, then its parts in order, then its footer as a small line, with at most five link
buttons beneath. A part with a picture MUST show it beside its text. A card MUST stay within 40 parts and 4,000
characters of text: once it runs short, a picture MUST be dropped before its text, a text that does not fit MUST be cut
and end "…", and a part with no room left MUST be left out.

#### Scenario: a long card
- **GIVEN** a card whose text runs past 4,000 characters
- **WHEN** it is sent to a channel
- **THEN** its text stops at 4,000 characters, the last ending "…"

### Requirement: BOT-018 Grades, plates, difficulties and mixes render as emoji
In every post and reply PIU Scores sends to Discord, a grade, plate, difficulty or mix written in the bot's emoji
marks MUST render as the table's emoji, and a mark with no emoji MUST be left out rather than shown as text.

| Mark | Renders as |
|---|---|
| a letter grade | its Phoenix letter, F to SSS+, or its grey broken version when the play broke; when the mark names Rise's art, Rise's own nine letters, F to SSS, and their broken versions |
| a plate | its Phoenix plate, Rough Game to Perfect Game; when the mark names Rise's art, Rise's Perfect Game, Full Combo (for an Ultimate Game) and No Miss (for a Superb Game) only |
| a difficulty | its folder's difficulty bubble: S1 to S26, D1 to D29 and co-op for 2 to 5 players, a half-double wearing its level's Doubles bubble on a mix with no doubles of its own. On a mix that has them it is written as text, "HD{level}". The bubble of a chart glows as HMLIST-010 says, once the bot has the glowing emoji (see BOT-024), and is the plain bubble until then or where the week's lists cannot be read |
| a mix | its logo: Phoenix, Phoenix 2, XX, and the Rise wordmark for both Rise mixes |

#### Scenario: a half-double
- **GIVEN** a Rise card lists an HD23 chart
- **WHEN** it is posted
- **THEN** the chart wears the D23 bubble

#### Scenario: a half-double beside doubles
- **GIVEN** a Phoenix 2 session holds a pass on Conflict HD21 and one on a D21
- **WHEN** its card is posted
- **THEN** the first row reads "HD21" as text and the second wears the D21 bubble

#### Scenario: a chart that glows
- **GIVEN** an S21 chart is one of the week's Phoenix 2 Hardmode charts, and the bot has the red S21 emoji
- **WHEN** a card that lists the chart is posted
- **THEN** the chart wears the red S21 bubble

### Requirement: BOT-019 A card Discord refuses goes as plain text
Where cards are sent as cards (`Discord:RichScoreMessages`), a card that Discord refuses for a channel or for a reply
MUST be sent there as its plain text (see BOT-021) instead.

#### Scenario: a channel that refuses cards
- **GIVEN** cards are sent as cards (`Discord:RichScoreMessages`), and a channel refuses the Daily Step card
- **WHEN** the card is posted
- **THEN** that channel receives the card's plain text

### Requirement: BOT-020 Every card goes as plain text where cards are off
Where cards are not sent as cards (`Discord:RichScoreMessages`), every card, posted or replied, MUST be sent as its
plain text (see BOT-021).

#### Scenario: a chart card with cards off
- **GIVEN** cards are not sent as cards (`Discord:RichScoreMessages`)
- **WHEN** a player picks a chart in `/piu chart`
- **THEN** the channel sees the card's plain text, with no jacket and no "Open chart page" button

### Requirement: BOT-021 The plain-text version of a card, and long messages
A card's plain text MUST be its header, parts and footer, one after another on their own lines with their emoji (see
BOT-018), and MUST drop its pictures, dividers, accent color and buttons. A post over 2,000 characters MUST be sent as
several messages, split between lines, a single line over 2,000 characters split within it; a reply over 2,000
characters MUST be cut to 1,999 and end "…".

#### Scenario: a long post
- **GIVEN** a plain-text post of 2,600 characters over 40 lines
- **WHEN** it is sent to a channel
- **THEN** the channel receives two messages, split between two lines

### Requirement: BOT-022 One channel's failure never stops another's
A post sent to several channels MUST be tried in each of them, and a channel that cannot be found, or that refuses the
post, MUST be passed over without stopping the others.

#### Scenario: a deleted channel
- **GIVEN** the Weekly Charts feed for Phoenix 2 is registered in two channels, one since deleted
- **WHEN** the weekly results are posted
- **THEN** the other channel receives them

### Requirement: BOT-023 A connection down five minutes is replaced
Where recurring jobs are not parked (`PreventRecurringJobs`), `check-discord-gateway` MUST run every two minutes,
UTC (see JOBS-002). Each run MUST replace the bot's connection to Discord with a new one when the bot is running and
its connection has been down for five minutes or more without a break, counted from the moment it dropped, or from the
moment the connection was opened when it never came up. The new connection MUST answer `/piu` as the old one did, the
old one MUST answer nothing from then on, and posts already under way on the old one MUST be allowed two minutes to
finish. A replacement that fails MUST leave the old connection in place for the next run to try again, and a bot that
is not running (see BOT-002) MUST be left alone.

#### Scenario: a dead connection
- **GIVEN** recurring jobs are not parked, and the bot's connection to Discord dropped six minutes ago and has not come back
- **WHEN** `check-discord-gateway` runs
- **THEN** the bot's connection is replaced with a new one

#### Scenario: a brief drop
- **GIVEN** recurring jobs are not parked, and the bot's connection dropped two minutes ago
- **WHEN** `check-discord-gateway` runs
- **THEN** the connection is left as it is

### Requirement: BOT-024 The bot makes its own glowing bubbles
Each time the bot connects to Discord it MUST look which glowing bubbles it is missing among its own emoji, one red and
one mint for each of S14 to S26 and D14 to D29, and MUST make each missing one from the plain bubble's picture, named
`{bubble}_rare` or `{bubble}_held`. One it already has MUST be left as it is. Where one cannot be made, the bot MUST go
on without it, and MUST try again the next time it connects.

#### Scenario: the first start
- **GIVEN** the bot has none of the glowing bubbles
- **WHEN** it connects to Discord
- **THEN** it makes all 58, `s14_rare` to `d29_held`

#### Scenario: a later start
- **GIVEN** the bot has all 58
- **WHEN** it connects to Discord again
- **THEN** it makes none
