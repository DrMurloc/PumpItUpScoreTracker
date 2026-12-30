---
prefix: PEERS
---
# Peers and score colors - who your scores are measured against and how they are painted

## Purpose

A signed-in player chooses on `/Account` who their peers are, in Your peers - their rivals, their competitive level,
their PUMBILITY peers and any of their communities, together - and, in Score colors and glow, which color system
paints their own scores and what makes a score glow. Wherever the site shows a player's own Phoenix-scored score - the
tier lists, Chart Details, the chart page, the PUMBILITY pages and the Sessions page - that score is measured against
those peers: its standing is printed as a place, tapping the score explains it source by source, and its color and
glow follow the player's choices. This spec owns that standing and its color. Who is in each source is the source's
own spec's (the competitive band, the PUMBILITY peers, a player's rivals, World and the country communities, see
CMTY-012, CMTY-013), as is the difficulty glow switch that shares the setting (see HMLIST-011), and which boards a
standing's sources open. Board players and board-only rivals are counted from PIU Scores' copy of the official PIU
site's weekly boards; the official site's own behavior is not described here.

## Requirements

### Requirement: PEERS-001 Your peers, and Score colors and glow
`/Account` MUST hold the two settings the table lists, open on the player's saved choices, each change in them saved
as it is made (see ACCOUNT-023), with no Save.

| Setting | What it holds |
|---|---|
| Your peers | "Every score of yours says where it stands: "#6 of 94 peers". Here you pick who those players are.", a window on one of the player's scores among their peers' (PEERS-022), the peer sources (PEERS-003), the tally (PEERS-005), and "Projected scores, personalized tier lists and Discord cards keep their own peers." |
| Score colors and glow | "How your own scores are painted, everywhere you look at them.", a window on five of the player's scores (PEERS-020), the nine color systems (PEERS-014), the glow rules under "What makes a score glow" (PEERS-016), and Show difficulty glow (see HMLIST-011) |

#### Scenario: a pick, with no Save
- **GIVEN** PlayerOne's color system is "Judgement spectrum"
- **WHEN** they pick "Podium" and open another page
- **THEN** their scores are painted by the podium

### Requirement: PEERS-002 The choice paints scores, and calibrates nothing
A player's peer choice MUST change only where their own scores stand and how they are painted, together with two
readers: Suggested Charts' reading of that standing (see SUGGEST-015) and the Account Stats widget's list of the
player's peers (see PROGWID-006). It MUST NOT change projected scores, the personalized tier lists, the PUMBILITY
pages' own peers or any Discord card, which keep the peer groups they are built on.

#### Scenario: rivals as peers
- **GIVEN** PlayerTwo ticks Rivals alone and saves
- **WHEN** they open `/Pumbility`
- **THEN** their projections are still drawn from their PUMBILITY peers
- **AND** their scores on the page are colored by where they stand among their rivals

### Requirement: PEERS-003 The four peer sources
A player's peers MUST be everyone in the sources they tick, together, each counted once, and MUST NOT include the
player themself. Each source MUST count the people the table gives, read for the mix and chart type of the score
being measured; a source with nobody in it on that mix or type MUST count nobody, and the others still count.

| Source, as the setting names it | Its help line | Who it counts |
|---|---|---|
| Rivals | "Everyone on your rivals list, also those who only stand on the official boards." | every rival the player holds (see RIVAL-002), board-only rivals included (see PEERS-008) |
| Competitive level | "Players within half a level of you." | the player's competitive peers for the chart's type (see RATING-009), on the mix's singles and doubles types only (see RATING-003) |
| PUMBILITY peers | "Players whose PUMBILITY is at most 500 below yours or 250 above." | the player's PUMBILITY peers for the chart's type (see PMBPLAY-007), board players included, on the mix's singles and doubles types only, on a mix that plays by Phoenix 2's PUMBILITY rules, and only when the player measured is the viewer |
| each community, under Your communities; for a player in none, "You aren't in one yet. You join your country's when you pick a country, and World when you go public." | none | the community's members other than those it has banned (see MEMBERS-009), while the player is still a member of it (see CMTY-008); of World, and of a country they are a guest of (see PLACE-005), its public members only |

#### Scenario: one player in two sources
- **GIVEN** PlayerThree ticks Rivals and the community Night Owls, and PlayerFour is both their rival and a Night Owls member
- **WHEN** PlayerThree's S21 score is measured
- **THEN** PlayerFour counts once among their peers

#### Scenario: a guest of a country
- **GIVEN** PlayerFive lives in Peru and is a guest of Chile, and ticks Chile alone
- **WHEN** their score is measured on a chart that three players from Chile have passed, one of them private
- **THEN** two peers have passed it

#### Scenario: a co-op chart
- **GIVEN** PlayerThree ticks Competitive level and Rivals
- **WHEN** their score on a co-op chart is measured
- **THEN** only their rivals count among its peers

### Requirement: PEERS-004 One choice for every mix, the competitive band by default
The peer choice MUST be one setting (`Universal__PeerSources`) for every mix and chart type. A player who has never
saved it MUST have Competitive level ticked alone; a player who saved with nothing ticked MUST have no peers. Your peers
MUST list the sources the player could tick on the mix in view, or on Phoenix 2 where that one does not score the
Phoenix way - Rivals, Competitive level and PUMBILITY peers, then their communities, the ones players made first, then
the countries they are in (see PLACE-009), then World, each group by name with a country noted "Your region" - and MUST
grey out PUMBILITY peers, unable to be changed, when the mix in view does not play by Phoenix 2's PUMBILITY rules.

#### Scenario: a player who never chose
- **GIVEN** PlayerFive has never changed their peers
- **WHEN** they open Your peers
- **THEN** Competitive level is ticked and nothing else is

#### Scenario: PUMBILITY peers on Phoenix
- **GIVEN** PlayerFive's mix in view is Phoenix
- **WHEN** they open Your peers
- **THEN** PUMBILITY peers is greyed out and reads "Not on this mix"

### Requirement: PEERS-005 Your peers counts each source, and the peers in all
Beside each source the setting MUST print how many people it holds on the mix PEERS-004 lists it for, not counting the
player, as the table says, and under the sources "Your peers right now" with how many people the ticked sources hold
together for singles and for doubles. The counts MUST follow every tick at once. While the player has no score the
window can show (see PEERS-022), a Competitive level or PUMBILITY peers that holds nobody MUST read "Starts with your
first scores"; Rivals with nobody in it MUST read "None yet".

| Source | Its count |
|---|---|
| Rivals, with no board-only rivals | "{n} players", or "1 player" |
| Rivals, with board-only rivals | "{n} players · {b} board-only", where n counts every rival once, the b board-only ones among them, or "1 player · 1 board-only" |
| Competitive level, PUMBILITY peers | "{s} singles · {d} doubles" |
| PUMBILITY peers on a mix without them | "Not on this mix" |
| a community | "{n} members", or "1 member" |

#### Scenario: an overlap counted once
- **GIVEN** PlayerSix's competitive band holds three singles players, one of whom is among their two rivals
- **WHEN** they tick Rivals beside Competitive level
- **THEN** "Your peers right now" reads 4 singles

### Requirement: PEERS-006 A community the player left stops being a source
A community the player has left, or has been banned from, MUST NOT be listed or count as a source, and the next change
in Your peers MUST remove it from the saved choice.

#### Scenario: a club left
- **GIVEN** PlayerSeven ticked the community Night Owls, has since left it, and has Your peers open
- **WHEN** they tick Rivals
- **THEN** Night Owls is not listed, and their saved choice does not name it

### Requirement: PEERS-007 What a standing counts
A score's standing MUST be read against the peers' passes on the chart, as the table says. A standing MUST exist only
for a score that is not broken, on a mix scored the Phoenix way (see CATALOG-002); on a list of a player's
records it MUST be read for their passing best, and on a session it MUST be read for each play's own score, against
the peers as they stand now. A score MUST have no standing to measure - no place and no percentile - when no peer
has passed the chart.

| Figure | How it is counted |
|---|---|
| a peer's pass | their best passing score on the chart; a broken best is never ranked |
| passed | the peers with a pass |
| broke | the peers whose only score on the chart is broken |
| not passed | the peers without a pass: those who broke it and those who never played it |
| better | the peers whose pass is strictly higher than the score; an equal pass is not |
| place | better + 1, so tied scores share a place |
| cohort | passed + 1: the peers who passed, and the player |
| percentile | (cohort - better) / cohort, 1 for first place |
| Perfect Games | the peers whose pass is 1,000,000 |

#### Scenario: a measured S21
- **GIVEN** PlayerEight's peers on an S21 are seven players: five passed it with 990,000, 985,000, 980,000, 970,000 and 960,000, one broke it and one never played it
- **WHEN** PlayerEight's 985,000 on it is measured
- **THEN** its place is 2 of a cohort of 6, the 985,000 tying it rather than beating it
- **AND** its percentile is 5 / 6, with 2 peers not passed and 1 broke

#### Scenario: nobody has passed it
- **GIVEN** PlayerEight's two rivals are their only peers and neither has passed a D23
- **WHEN** PlayerEight's pass on it is measured
- **THEN** it has no standing to measure

### Requirement: PEERS-008 Board players count through the weekly official boards
A board-only rival and a PUMBILITY peer who is a board player MUST be counted from the mix's latest sealed week of the
official boards (see SWEEP-011), official rows only and never a supplemented one, as the table says, and so only on
the charts that week holds a placement of theirs on.

| From the official boards | In a standing |
|---|---|
| a board-only rival's placement on the chart, under their tag | a pass at that score, from the official board |
| a board player's placement on the chart, under any tag that is theirs | one pass at their highest score, from the official board |
| no placement of theirs on the chart | no pass: they count among those who have not passed it |
| the date the week was sealed | the date the popover quotes (PEERS-012), shown only when a pass from the official board is counted |
| the placement's level | not used |

#### Scenario: a board-only rival
- **GIVEN** PlayerNine's board-only rival placed 975,000 on an S22 in the latest sealed week
- **WHEN** PlayerNine's 970,000 on that S22 is measured against their rivals
- **THEN** the rival counts as a pass above it, from the official board

### Requirement: PEERS-009 Whose peers measure a score, and whose colors paint it
A score MUST be measured against the peers that the player it belongs to chose when that player is the viewer, and
against that player's Competitive level alone when anyone else is looking, whatever either of them chose. The color
system and glow rule MUST always be the viewer's own, and a visitor who is not signed in MUST see the defaults of
PEERS-014 and PEERS-016.

#### Scenario: another player's Sessions page
- **GIVEN** PlayerTen chose their rivals as their peers, and PlayerEleven opens PlayerTen's public Sessions page
- **WHEN** PlayerTen's scores are shown
- **THEN** they are measured against PlayerTen's competitive peers
- **AND** they are painted with PlayerEleven's color system

### Requirement: PEERS-010 How fresh a standing is
A standing MUST read the player's own scores as they are when the page asks for it, so a score just saved is measured
at once. The peers' scores MUST be up to 15 minutes old, who is in a player's competitive band and in a community up
to an hour old, and who their PUMBILITY peers are as old as the PUMBILITY section keeps them (see PMBPLAY-009); a
change to which sources are ticked, or to who the player's rivals are, MUST count from the next time a standing is
read. The saved choices MUST apply from the next page load, and at once on `/Account`.

#### Scenario: a new rival
- **GIVEN** PlayerTwelve ticks Rivals and adds a rival who passed an S20 a week ago
- **WHEN** PlayerTwelve next opens a page showing their S20 score
- **THEN** that rival's pass is counted in its standing

### Requirement: PEERS-011 The standing beside a score
Where a surface prints a measured score's standing, it MUST read as the table says, and a broken score, or a score no
peer has passed, MUST print nothing.

| The score | Its standing |
|---|---|
| a Perfect Game that other peers also hold | "PG · {Perfect Games} of {passed} peers have it" |
| any other measured score | "#{place} of {cohort} peers" |

#### Scenario: a shared Perfect Game
- **GIVEN** 12 of the 88 peers who passed a chart hold a Perfect Game on it
- **WHEN** PlayerThirteen's Perfect Game on it is shown with its standing
- **THEN** the standing reads "PG · 12 of 88 peers have it"

### Requirement: PEERS-012 Tapping a score explains its standing
Tapping a player's own score, or its printed standing, MUST open a popover saying where it stands, as the table says,
and the tap MUST NOT also open what the score sits on. Enter or Space on the score MUST open or close it, and Escape
or a tap anywhere outside it MUST close it. A broken score MUST NOT open one, and none opens before the page's live
connection is up (see PAGE-002). "Who has not passed" MUST read "Every peer has passed it", "One more hasn't passed
it" or "{n} more haven't passed it", followed by " ({k} broke)" when any broke; the whole percent MUST be rounded to
the nearest, a half going to the even one.

| State | The popover says |
|---|---|
| the viewer has nothing ticked and the score was not measured | "You have no peer groups selected.", then "Scores render plain until you choose some." and "Choose peers ›", which opens Your peers |
| no standing has been read for the score yet | "Still working out where this sits." |
| no peer has passed the chart | "None of your {n} peers have passed this yet." ("None of your peers have passed this yet." with no peers), "{k} of them tried and broke." when any broke, and each source as "{icon} 0 / {members}", joined by " · " |
| measured | the standing of PEERS-011 in the score's color, then "You beat {percentile as a whole percent}% · {who has not passed}", the source lines of PEERS-013, the chart's song and difficulty, and "* Official board data, as of {day} {month}." when a pass from the official board is counted |

#### Scenario: the measured S21
- **GIVEN** PlayerEight's 985,000 on an S21 is measured as in PEERS-007
- **WHEN** PlayerEight taps it
- **THEN** the popover leads with "#2 of 6 peers"
- **AND** its next line reads "You beat 83% · 2 more haven't passed it (1 broke)"

### Requirement: PEERS-013 One line per source
A measured score's popover MUST give each source counted a line, rivals first, then the communities - the player's
own clubs by name, then countries by name, then World - then Competitive level, then PUMBILITY peers. Each line MUST
read as the table says, and where the surface lets it, choosing a line MUST open the chart's leaderboard on that
source's board (see CHARTLB-004).

| Part | Reads |
|---|---|
| icon | ⚔ for Rivals, 📊 for Competitive level, 💎 for PUMBILITY peers, 👥 for a community |
| name | "Rivals", "Competitive level ±0.5", "PUMBILITY peers", the community's name, or "{country} · Region" |
| its place | "#{place} of {passed in the source + 1}", or "No passes yet" when nobody in the source passed it |
| under the name | "{n} haven't passed it" for the source's members without a pass, and "{n} from the official board*" for the passes read from the official boards, joined by " · ", each only when not zero |

#### Scenario: a rival line
- **GIVEN** PlayerFourteen ticked Rivals and Competitive level, and two of their four rivals passed a D22, both higher
- **WHEN** PlayerFourteen opens the popover on their D22
- **THEN** its first line reads "Rivals" with "2 haven't passed it" and "#3 of 3"

### Requirement: PEERS-014 The nine color systems
A player's own score MUST be painted by the color system they chose (`Universal__ScoreColors`), as the table says,
"Judgement spectrum" for a player who never chose. The seven standing systems MUST paint a score with no standing to
measure in plain ink; "Actual letter grade" and "No color" MUST NOT read the standing. A broken score MUST NOT be
painted under any system.

| System, as the setting names it | Paints a score by | From the bottom up |
|---|---|---|
| Judgement spectrum | its percentile, on the rarity scale (see THEME-006) | grey, silver, green, gold, ice blue, prism, at 0.25 / 0.50 / 0.75 / 0.90 / 0.99 |
| Classic | its percentile | grey, white, green, blue, purple, orange, pink, at 0.10 / 0.25 / 0.50 / 0.75 / 0.90 / 0.99 |
| Letter-grade metals | its percentile | the grade colors of THEME-011: below-A green, A copper, AAA silver, S gold, SSS ice, then SSS+, at 0.25 / 0.50 / 0.75 / 0.90 / 0.99 |
| Podium | its place | plain ink below 3rd, copper 3rd, silver 2nd, gold 1st |
| Single hue | its percentile | six steps of the mix's own hue from dark to bright, at 0.25 / 0.50 / 0.75 / 0.90 / 0.99 |
| Result screen | its percentile | the judgment colors (see THEME-013): Miss, Bad, Good, Great, Perfect, at 0.25 / 0.50 / 0.75 / 0.90 |
| Three steps | its percentile | plain ink, gold, ice blue, at 0.50 / 0.90 |
| Actual letter grade | its own letter grade on its mix | the grade's own color (see THEME-011) |
| No color | nothing | plain ink |

#### Scenario: a tied first on the podium
- **GIVEN** PlayerFifteen's color system is "Podium" and one peer ties their best on an S19, nobody higher
- **WHEN** the S19 score is shown
- **THEN** it is painted gold

#### Scenario: nobody measured it
- **GIVEN** PlayerFifteen's color system is "Classic" and none of their peers has passed a D24
- **WHEN** their pass on it is shown
- **THEN** it is in plain ink

### Requirement: PEERS-015 The color system choices
Score colors and glow MUST offer the nine systems of PEERS-014 as one choice, each drawn as eight places in its own
colors, the seven that paint by standing under "Peer standing", and under them a line saying what the one picked does.

#### Scenario: picking a system
- **GIVEN** PlayerFifteen's color system is "Judgement spectrum"
- **WHEN** they pick "No color"
- **THEN** the window's scores turn to plain ink

### Requirement: PEERS-016 The glow rules
A player's own score MUST glow by the one glow rule the player chose, as the table says, Top 10% for a player who never
chose, whatever their color system. A Perfect Game MUST glow under every rule but Nothing glows, and a broken score MUST
NOT glow under any. The two grade rules MUST need no peers. A number typed outside its rule's limits MUST be brought to
the nearest limit, and choosing a rule MUST use the number last given for it on this visit to the page. Only the chosen
rule's number is saved: after a reload the others MUST stand at their defaults.

| Rule, as the setting names it | Its number: limits, default | A score glows when |
|---|---|---|
| Perfect Games only ("A 1,000,000 glows. Nothing else does.") | none | it is a Perfect Game |
| Top {N} place / places ("Among your peers. Ties share a place.") | 1 to 50, 1 | its place is N or better |
| Top {N} % ("Of your peers.") | 1 to 50, 10 | its percentile is at least 1 - N/100 |
| Under {N} points from the next grade ("Needs no peers.") | 1 to 5,000, 1,000 | it is strictly fewer than N points below its next grade's floor on its own mix, or below 1,000,000 at the top grade |
| In the last {N} % of a grade | 1 to 100, 20 | it has covered at least (100 - N)% of its grade's width, counted in whole points, so a score on that edge glows |
| Nothing glows ("Perfect Games included.") | none | never |

#### Scenario: Top 10% at the line
- **GIVEN** PlayerSixteen's glow rule is Top 10% and their S20 sits at percentile 0.90
- **WHEN** the S20 score is shown
- **THEN** it glows

#### Scenario: under 1,000 points
- **GIVEN** PlayerSixteen's glow rule is Under 1,000 points from the next grade, on Phoenix 2
- **WHEN** their 989,050 and their 968,900 are shown
- **THEN** the 989,050, 950 from SSS, glows
- **AND** the 968,900, 1,100 from S, does not

### Requirement: PEERS-017 One glow, or brighter the closer
Every peer rule MUST light a score with the one glow. Under a grade rule the player MUST be able to choose One glow,
the default, or Brighter the closer, which MUST be faint where the rule's window opens and grow to its strongest at
the next grade; the choice MUST be offered beneath the grade rule that is selected. The popover's standing MUST wear
the score's color without its glow.

#### Scenario: closing in
- **GIVEN** PlayerSeventeen's rule is Under 1,000 points from the next grade, Brighter the closer
- **WHEN** a score 900 points from its next grade and one 100 points from it are shown
- **THEN** both glow, the second more strongly

### Requirement: PEERS-018 The grade rules' quick picks
Each grade rule MUST carry quick picks that set its number while it is the one selected - 500, 1,000, 2,500 and 5,000
points for Under N points, and 10%, 20%, 30%, 50% and 100% for In the last N % - and In the last N % MUST say what its
number means for two grades: "The last {a} points of an S, {b} of an AAA.", for a width of 5,000 and 10,000 points.

#### Scenario: a quick pick
- **GIVEN** PlayerEighteen's glow rule is In the last 20 % of a grade
- **WHEN** they press the quick pick 30%
- **THEN** the rule reads In the last 30 % of a grade
- **AND** its line reads "The last 1,500 points of an S, 3,000 of an AAA."

### Requirement: PEERS-019 Under a grade rule the popover says how far
While a grade rule is the player's glow rule, the popover MUST carry, in every state of PEERS-012, a line "{points}
to {next grade}" - "{points} to a Perfect Game" at the top grade - beside "{share}% of the way through {grade}", the
share rounded down; a Perfect Game MUST carry no such line, nor any score under a peer rule.

#### Scenario: the line on an SS+
- **GIVEN** PlayerNineteen's glow rule is In the last 20 % of a grade, on Phoenix 2
- **WHEN** they open the popover on their 989,050
- **THEN** it reads "950 to SSS" and "81% of the way through SS+"

### Requirement: PEERS-020 The window of Score colors shows the player's own scores
The window of Score colors and glow MUST show five of the player's own passing scores on the mix in view, or on Phoenix
2 where that mix does not score the Phoenix way (see CATALOG-002), picked so that their places lie as far apart as the
player's scores allow, with one on a chart that glows red and one on a chart that glows green among them where the
player has a place on such (see HMLIST-011), and scores without a place only where fewer than five have one. Each MUST
stand with its bubble, jacket, score, grade, plate and standing, painted and lit by the choices as they stand in the
setting (see PEERS-021). A player with fewer than five such scores MUST see sample scores instead (see ACCOUNT-022).
Pressing a score there MUST NOT open a popover.

#### Scenario: picking a system
- **GIVEN** PlayerTwenty's window shows a score in 1st place among their peers and one in 16th
- **WHEN** they pick "Podium"
- **THEN** the first turns gold and the second is in plain ink

### Requirement: PEERS-021 A chosen system paints every own score the same way
Every surface that shows a player's own Phoenix-scored score with its standing MUST paint and light it by PEERS-014 and
PEERS-016 from one standing, so the color, the glow, the printed standing and the popover never disagree.

#### Scenario: the card and its popover
- **GIVEN** PlayerOne's S21 is gold on `/TierLists`
- **WHEN** they tap that S21 score on its card
- **THEN** the popover's standing is gold too

### Requirement: PEERS-022 The window of Your peers shows one score among the peers'
The window of Your peers MUST show one of the player's own passing scores, on the mix PEERS-020 picks its scores from.
It MUST be one of their fifty best by PUMBILITY, or of their fifty highest while none is worth any, co-op left out; of
singles or doubles, whichever has more of the ticked peers; and of those one with ticked peers above it and below it
where there is such a score, the one most of them have passed first. It MUST stand with its standing against the peers
ticked, and under it every peer's passing score on that chart as a dot between 900,000 and 1,000,000, lower ones at the
left edge, a rival's in a color of its own and so a member's of a ticked community that players made, the rest in grey,
and the player's place among them marked "You". Under the dots it MUST say "You beat {percent}%." with who has not
passed the chart, or, where no ticked peer has passed it, "None of your {n} peers have passed this yet.", the number
left out for a single one, with how many tried and broke, and one line per source ticked with the player's place in it,
or "No passes yet". Every tick MUST move the dots, the standing and the lines at once. With nothing ticked it MUST say
"Nobody to measure it against, so it's plain.". The dots MUST carry no player's name and no exact score.

#### Scenario: ticking Rivals
- **GIVEN** PlayerTwentyOne has Competitive level ticked alone, and two rivals outside their competitive level passed the chart in the window
- **WHEN** they tick Rivals
- **THEN** two dots more stand in the window, in the rivals' color
- **AND** the standing counts two peers more
