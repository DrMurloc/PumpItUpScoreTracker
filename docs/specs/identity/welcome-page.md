---
prefix: WELCOME
claims:
  routes: [/Welcome, /Login, /Privacy, /About]
  jobs: [count-scores]
---
# Welcome, About and Privacy - what visitors read before they sign in

## Purpose

The Welcome page is PIU Scores' front door for visitors who are not signed in: a pitch, the sign-in buttons, the
site's live numbers and a showcase of the public pages, served at `/Welcome` and `/Login` as one whole document that
needs no live connection. A visitor who opens the home page without signing in is sent there. The About page names
the maintainer, who built and runs the site, links its source code and its privacy notice, credits the original
concept and Pumpout, and says how to ask for an account or data change the site cannot make itself. `/Privacy`
serves the site's privacy notice. The sign-in itself (see SIGNIN-001), the account setup that follows a first
sign-in (see SETUP-001), the Welcome page's head (see SEO-011) and its theme (see THEME-004) have specs of their own.
On the live site the page loads Microsoft Clarity, and the privacy notice links an outside request form; neither
service's behavior is described here.

## Requirements

### Requirement: WELCOME-001 The Welcome page is for visitors who are not signed in
The Welcome page MUST be served at `/Welcome` and at `/Login`, the same page at both, to a visitor who is not signed
in, and a visitor who is not signed in and opens `/` MUST be sent to `/Welcome`, the address's query left behind,
before any page is drawn. A signed-in player who opens `/` MUST get their home page, and one who opens `/Welcome` or
`/Login` MUST be sent on as SIGNIN-008 says.

| Address | A visitor who is not signed in | A signed-in player |
|---|---|---|
| `/` | sent to `/Welcome` | their home page |
| `/Welcome` | the Welcome page | sent on (see SIGNIN-008) |
| `/Login` | the Welcome page | sent on (see SIGNIN-008) |

#### Scenario: a visitor opens the home page
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/`
- **THEN** they land on `/Welcome` and see the Sign in card

### Requirement: WELCOME-002 The Welcome page arrives whole, with a top bar of its own
The Welcome page MUST arrive as one complete document in its first response and MUST NOT open a live connection, so
nothing on it needs a script. It carries no app bar (see NAV-001): in its place it MUST carry a top bar of its own
that stays at the top of the screen as the page scrolls, holding the PIU SCORES wordmark linking to `/`, then the
links Tier Lists (`/TierLists`), Leaderboards (`/OfficialLeaderboards`) and Charts (`/Charts`), with no search box,
no mix pill and no sign-in button. At 960 pixels wide and narrower the three links MUST take a row of their own
under the wordmark.

#### Scenario: a reader that runs no script
- **GIVEN** a reader that runs no script
- **WHEN** it requests `/Welcome`
- **THEN** the sign-in card, the live numbers and the showcase are all in the HTML

### Requirement: WELCOME-003 The page's sections, in order
The Welcome page MUST show the sections in the table, in that order, with the headings and lines the table quotes.
Wider than 960 pixels the sign-in card MUST sit beside the pitch and the live numbers; at 960 pixels and narrower
the hero MUST stack the pitch, then the sign-in card, then the live numbers.

| Section | Heading | What it holds |
|---|---|---|
| Hero | "Track the grind." / "Find your next pass." under "Score tracking for Pump It Up" | the pitch "PIU Scores keeps your whole Pump It Up history, imported straight from your PIUGAME account, and turns it into tier lists, rankings, and recommendations tuned to how you actually play." and "Free, and built by a player."; the sign-in card (see WELCOME-004); the live numbers (see WELCOME-005, WELCOME-006) |
| Showcase | "See where you stand", "Everything below is live site data — the actual product, not screenshots." | four cards: the tier list (see WELCOME-007), This week's charts (see WELCOME-008), One-click import and Watch yourself climb (see WELCOME-009) |
| More than a tracker | "More than a tracker", "Make it your home base — and run your scene from it." | four tiles, none a link: "A home page that's yours" under "For you"; "Run real events" under "For your scene", marked LIVE; "Tournaments and qualifiers" under "For competitors", tagged "Expanding soon"; "Discord, wired in" under "For your community" |
| Stewardship | "New mix. Same you.", "This is community infrastructure, not a data silo." | the mix timeline (see WELCOME-010) and three tiles: "Private by default", "Your data is yours", "Built for toolmakers" with its "API docs" link |
| Browse | "No account needed to look around", "The tier lists, rankings, and calculators are open — sign in when you want your own scores in the picture." | three cards: Tier Lists ("Which charts are honest for their level — and which lie."), World Rankings ("Mirrored official leaderboards, player compare, country boards.") and Calculators ("Phoenix score math, life gauge, rating what-ifs.") |
| Footer | none | "PIU Scores — free, ad-free, built by a player", "Full Privacy Policy", "API for tool makers", and the line "English · 한국어 · 日本語 · Español · Español (España) · Português · Français · Italiano · Mrglglgl", none of its names a link |

#### Scenario: the order down the page
- **GIVEN** a visitor who is not signed in
- **WHEN** they scroll `/Welcome` from top to bottom
- **THEN** they pass the hero, "See where you stand", "More than a tracker", "New mix. Same you." and "No account needed to look around", then the footer

### Requirement: WELCOME-004 The sign-in card
The hero's sign-in card MUST be headed "Sign in" and tell a player whom a deletion or a merge has just signed out what
happened (see DELDATA-013, MERGE-012). It MUST say "New here? Signing in creates your account automatically — no forms,
no site password.", and offer three buttons in this order: Log In With Discord (`/Login/Discord`), Log In With Google
(`/Login/Google`) and Log In With PIUGAME (`/PiuGameLogin`). Each button MUST carry the return address the visitor
arrived with, when SIGNIN-008 keeps it. Under the buttons the card MUST say that the PIUGAME sign-in goes directly to
the official PIU site and that the password is never stored or logged here; then "Already have an account? Any sign-in
method you've linked works — and you can link more from your Account page." with a "Full Privacy Policy" link; and below
the card "Just browsing?" with "Explore the tier lists" linking to `/TierLists`. PIU Scores treats the PIUGAME password
as an import does (see IMPORT-014).

#### Scenario: a visitor sent here by a page
- **GIVEN** a visitor who is not signed in opens `/Login?returnUrl=/Developers`
- **WHEN** they look at the sign-in card
- **THEN** the Discord button goes to `/Login/Discord?returnUrl=%2FDevelopers`
- **AND** the PIUGAME button goes to `/PiuGameLogin?returnUrl=%2FDevelopers`

### Requirement: WELCOME-005 The live numbers
The hero MUST show the four numbers in the table, each counted as the table says and written whole with digit
grouping in the page's language (see LANG-010). Scores tracked MUST be the last count of `count-scores` (see
WELCOME-016). The others MUST be held for up to six hours before they are counted again, so a new account or community
can take up to six hours to show, except that a deleted community MUST leave the Communities count from the next time it
is read.

| Label | What it counts |
|---|---|
| Scores tracked | every player's record on every chart of every mix (see BEST-001), the seasons' own copies not counted |
| Players | every account, private ones and ones waiting for the account purge (see PURGE-001) included |
| Countries | the different countries set on those accounts |
| Communities | every community except the places (see PLACE-001), private ones included |

#### Scenario: a private player counts
- **GIVEN** PlayerOne, whose profile is private and whose country is Peru, created their account seven hours ago, and no other account has Peru
- **WHEN** a visitor opens `/Welcome`
- **THEN** Players counts PlayerOne
- **AND** Countries counts Peru

### Requirement: WELCOME-006 The 30-day pulse
Under the numbers the hero MUST draw one bar per day, oldest first and today, in UTC, last, from the first of the last
30 days, today included, on which a score was recorded, or from the first of the 30 when none was. A bar MUST count the
plays kept that day in every player's play history (see HISTORY-001), each on the date its own time gives, whatever its
time zone, but on the first of the 30 days only those from 00:00 UTC on. It MUST leave out the history seeded from
records when the play history began, and a day with none MUST draw an empty bar. Every bar MUST be drawn against a cap -
the daily count nine-tenths of the way up the window's counts, sorted lowest to highest and rounded down to a day, and
never below 1 - so a day at or above the cap draws a full bar. The caption MUST read "Scores recorded, last {0} days"
with the number of bars, beside the exact total of the bars' counts. The counts MUST be the last ones of `count-scores`
(see WELCOME-016).

#### Scenario: a spike draws a full bar without flattening the rest
- **GIVEN** the last 30 days each recorded 1,500 scores except one day that recorded 33,700
- **WHEN** a visitor opens `/Welcome`
- **THEN** the 33,700 day and every other day draw full bars
- **AND** the caption reads "Scores recorded, last 30 days" beside 77,200

#### Scenario: a young journal
- **GIVEN** today is 2026-07-12 and, of the last 30 days, scores were first recorded on 2026-07-03
- **WHEN** a visitor opens `/Welcome`
- **THEN** the pulse draws 10 bars, 2026-07-03 through 2026-07-12

### Requirement: WELCOME-007 The tier list card shows Phoenix 2's Singles 21 folder
The showcase's first card MUST be headed "Tier lists, backed by data" beside an S21 difficulty bubble, with a tag
"From {0} scores" giving Scores tracked (see WELCOME-005) shortened as the table says, and the line "Difficulty bands
computed from the community's real pass and score data — recalculated as scores come in, not argued into a wiki."
It MUST show Phoenix 2's Singles 21 charts as `/TierLists` ranks them by Pass Difficulty for everyone (see TIERS-005), in
the bands Easy, Medium, Hard and Very Hard in that order, leaving out a band with no chart and every other band of the
list; each band MUST show its first two charts in the order `/TierLists` shows them (see TIERS-008), with their jackets
and song names, then "+ {0} more" when it holds more. The card MUST end with "Every level, Singles and Doubles" linking
to `/TierLists`, and MUST be held for up to an hour before it is read again.

| Scores tracked | The tag shows |
|---|---|
| under 1,000,000 | the whole number, digit-grouped: "From 987,654 scores" |
| 1,000,000 and over | the millions, rounded to one decimal place with a trailing .0 dropped and the page language's decimal mark (see LANG-010), then `M+`: 1,013,507 shows "From 1M+ scores", 1,540,000 shows "From 1.5M+ scores", 1,960,000 shows "From 2M+ scores" |

#### Scenario: a band with three charts
- **GIVEN** Phoenix 2's Singles 21 folder, ranked by Pass Difficulty, holds three Hard charts, Gargoyle first
- **WHEN** a visitor opens `/Welcome`
- **THEN** the Hard row names Gargoyle and the next chart, then "+ 1 more"

### Requirement: WELCOME-008 This week's charts card shows Phoenix 2's weekly board
The second card MUST be headed "This week's charts", with the line "One shared board, one week — everyone posts their
best on the same charts.", and MUST show up to two charts from Phoenix 2's weekly board: the charts holding an entry
that is not broken first, then the lower level first. Each row MUST show the chart's jacket, song name and difficulty
bubble, and, when the chart holds an entry that is not broken, "leader" with the highest such entry's score and no
player's name. Beside the heading a tag "Rotates in {0}d {1}h" MUST count down to the board's earliest chart
expiration in whole days and hours, rounded down, worked out at each request and never below zero, and MUST be left
out when the board holds no chart. When the board holds more charts than those shown, the card MUST say "+ {0} more
on this week's board" with how many. The card MUST end with "See the full board" linking to `/WeeklyCharts`. The
charts, the leaders and the expiration MUST be held for up to an hour before they are read again, so for up to an
hour after the board rotates the tag reads "Rotates in 0d 0h".

#### Scenario: an empty chart waits behind a played one
- **GIVEN** Phoenix 2's weekly board holds eight charts, and only its D24 chart holds an entry, PlayerTwo's unbroken 951,200
- **WHEN** a visitor opens `/Welcome`
- **THEN** the first row is the D24 chart with "leader" and 951,200, and no player's name
- **AND** the card says "+ 6 more on this week's board"

### Requirement: WELCOME-009 The sample cards and tiles are fixed
The One-click import and Watch yourself climb cards MUST show fixed sample values, the same for every visitor and
never read from anyone's account: three sample scores with their grades and plates, an import meter reading "2,431
scores imported from PIUGAME" and a session roundup line on the first; a PUMBILITY of 68,412 marked "Top 8% ·
Sapphire" and a title 73% of the way to the next on the second. The illustrations on the More than a tracker tiles -
"3 viewers watching", the "Qualifiers open" and "March of Murlocs · Stamina" chips and the sample Discord message -
MUST be fixed in the same way. The first card MUST end with "Sign in and import yours", which jumps to the sign-in
card, and the second with "Browse every title — no account needed", linking to `/Titles`.

#### Scenario: a sample, not a player
- **GIVEN** two visitors open `/Welcome` on different days
- **WHEN** they look at Watch yourself climb
- **THEN** both see a PUMBILITY of 68,412

### Requirement: WELCOME-010 The mix timeline names every mix
The stewardship section MUST say "When a new mix arrives, nothing here resets. Every score you've recorded stays — to
look back on, compare against, and build from. {0} mixes on record, side by side, 1999 to today." with the number of
mixes PIU Scores knows (see CATALOG-001), and under it MUST name every one of those mixes by its display name, in
timeline order from The 1st Dance Floor to Phoenix 2, between "1999 —" and "— Today". The mix names MUST NOT be
links, and they MUST NOT be translated.

#### Scenario: the newest end of the line
- **GIVEN** a visitor opens `/Welcome`
- **WHEN** they read the end of the mix timeline
- **THEN** it reads Phoenix, Rise Arcade, Rise, Phoenix 2, then "— Today"

### Requirement: WELCOME-011 Every link leads somewhere a visitor may go
Every link on the Welcome page MUST lead to one of the places in the table, each open to a visitor who is not signed
in, and MUST open in the same tab unless the table says otherwise.

| Link | Goes to |
|---|---|
| the wordmark | `/`, which brings a visitor who is not signed in back to `/Welcome` (see WELCOME-001) |
| Tier Lists, Explore the tier lists, Every level, Singles and Doubles, the Tier Lists browse card | `/TierLists` |
| Leaderboards | `/OfficialLeaderboards` |
| Charts | `/Charts` |
| See the full board | `/WeeklyCharts` |
| Browse every title — no account needed | `/Titles` |
| World Rankings | `/PlayerRankings` |
| Calculators | `/PhoenixCalculator` |
| API docs, API for tool makers | the API's documentation at `/swagger` |
| Full Privacy Policy, in the card and in the footer | `/Privacy`, in a new tab |
| the three sign-in buttons | the sign-ins in WELCOME-004 |
| Sign in and import yours | the sign-in card on the same page |

#### Scenario: the import card does not wall a visitor
- **GIVEN** a visitor who is not signed in, far down `/Welcome`
- **WHEN** they choose "Sign in and import yours"
- **THEN** the page scrolls back to the sign-in card, and no other page opens

### Requirement: WELCOME-012 The Welcome page's language and analytics
The Welcome page's text MUST be written in the page's language (see LANG-002), except the PIU SCORES wordmark, the
mix names, the language names in the footer, the label the mix timeline gives screen readers, and, on the sample
cards and tiles, the song names, grades, plates, title and event name and the bot's name with its BOT tag, which MUST
read the same in every language. The page MUST load the Microsoft Clarity analytics script exactly where every page
under the app bar does (see PAGE-018).

#### Scenario: a Korean visitor
- **GIVEN** a visitor whose browser asks for `ko-KR`
- **WHEN** they open `/Welcome`
- **THEN** the sign-in card's heading is in 한국어
- **AND** the mix timeline still reads "Phoenix 2"

### Requirement: WELCOME-013 A failed read fails the whole page
When any of the Welcome page's reads fails - the numbers, the pulse, the tier list or the weekly board - the request
MUST fail as a server failure does (see PAGE-013) rather than answer with a part-drawn Welcome page.

#### Scenario: the database is down
- **GIVEN** the site runs outside development, the database is unreachable, and none of the page's reads is held from an earlier request
- **WHEN** a visitor opens `/Welcome`
- **THEN** they see the error page

### Requirement: WELCOME-014 The About page
`/About`, open to everyone, signed in or not, MUST be headed "About The Site" and hold what the table lists, in that
order. Its own links MUST open as the table says. The heading, Source Code, Components, Privacy Policy and the two credit
lines above the Pumpout credit MUST be in the page's language; the Pumpout credit and the contact line MUST read in English
in every language.

| On the page | What it is | Opens |
|---|---|---|
| Source Code | a link to the site's public source repository | a new tab |
| Components | a link to the storybook (see STORY-001) | the same tab |
| Privacy Policy | a link to `/Privacy` | a new tab |
| "Site constructed and maintained by …" | names the maintainer, who built the site and maintains it | not a link |
| "Original Concept (excel score tracking) Constructed by …" | credits the person who built the spreadsheet tracker the site grew from | not a link |
| The Pumpout credit | thanks Pumpout's team for the mix, song and chart information, linking Pumpout's credits, and thanks two more people by name, each linked | Pumpout's credits in a new tab; the two people's pages in the same tab |
| The contact line | says that account or data management the website does not offer is asked for by email or by a Discord message to the maintainer | the email link opens the visitor's mail program |

#### Scenario: a player who wants a change the site cannot make
- **GIVEN** PlayerFour wants an account change that `/Account` and Your Data do not offer
- **WHEN** they open `/About`
- **THEN** the page tells them to ask the maintainer by email or by a Discord message

### Requirement: WELCOME-015 The privacy notice
`/Privacy`, open to everyone, signed in or not, MUST serve the site's privacy notice on its own, with no app bar (see
NAV-001) and no document title of its own, the words "Privacy Policy" showing as plain text above it, in English in
every language. The notice MUST be headed PRIVACY NOTICE and dated "Last updated May 04, 2022", open with a summary
of key points, and list a table of contents whose entries jump to the fifteen numbered sections in the table. Its
contact section MUST give an email address and a postal address, and its request section MUST link an outside
request form for reviewing, updating or deleting data.

| # | Section |
|---|---|
| 1 | What information do we collect? |
| 2 | How do we process your information? |
| 3 | What legal bases do we rely on to process your personal information? |
| 4 | When and with whom do we share your personal information? |
| 5 | Do we use cookies and other tracking technologies? |
| 6 | How do we handle your social logins? |
| 7 | How long do we keep your information? |
| 8 | How do we keep your information safe? |
| 9 | Do we collect information from minors? |
| 10 | What are your privacy rights? |
| 11 | Controls for do-not-track features |
| 12 | Do California residents have specific privacy rights? |
| 13 | Do we make updates to this notice? |
| 14 | How can you contact us about this notice? |
| 15 | How can you review, update, or delete the data we collect from you? |

#### Scenario: from the Welcome page's footer
- **GIVEN** a visitor whose page language is Français is on `/Welcome`
- **WHEN** they choose "Full Privacy Policy" in the footer
- **THEN** `/Privacy` opens in a new tab, in English, dated "Last updated May 04, 2022"

### Requirement: WELCOME-016 `count-scores` counts the scores, never a visitor
Where recurring jobs are not parked (`PreventRecurringJobs`), `count-scores` MUST run at 00:10, 06:10, 12:10 and 18:10
UTC every day and count, over every mix together, Scores tracked (see WELCOME-005) and the plays of each day in the
pulse (see WELCOME-006). It MUST keep both for the page, replacing the count before it in one step. A request for the
Welcome page MUST NOT count either: it shows the last count, however old, and while there has never been one it leaves
out Scores tracked, the pulse and the tier list card's "From {0} scores" tag. The job MUST read a small part of the
scores at a time and rest after each as long as the part took, so that other work gets through, and one that fails or
that a restart cuts off MUST leave the last count as it was.

#### Scenario: scores recorded since the last count
- **GIVEN** `count-scores` counted 1,500,000 scores at 18:10 UTC, and 2,000 more have been recorded since
- **WHEN** a visitor opens `/Welcome` at 20:00 UTC
- **THEN** Scores tracked reads 1,500,000

#### Scenario: a site that has never counted
- **GIVEN** `count-scores` has never run
- **WHEN** a visitor opens `/Welcome`
- **THEN** the hero shows Players, Countries and Communities
- **AND** it shows neither Scores tracked nor the pulse
