---
prefix: CARD
claims:
  discord: [session card, titles card]
---
# Discord session cards - a community channel's card per session, and the titles card

## Purpose

When a public player's saved scores are announced and captured, PIU Scores posts one session card about that batch to
the Discord channels of their communities: the stats that moved, the titles and folder milestones reached, their place
on this week's board and today's Daily Step, the scores worth reading with their jackets and captions, a count of the
rest, and the folders the batch passed in, with a link to the batch's session on their Sessions page. Titles an
official import shows on their own, with no score changed, post a titles card instead. When saved scores are announced
is the score batches spec's, what a batch's highlights and milestones are is the session highlights spec's, which
channels receive a card and in which language is the Discord feeds spec's (see FEEDS-009, FEEDS-010), and how a card
renders on Discord, or goes as its plain text, is the bot's (see BOT-017, BOT-021). What Discord itself does is not
described here.

## Requirements

### Requirement: CARD-001 Each captured batch posts one session card
For a public player, each `ScoreHighlightsCapturedEvent` (see HILITE-001) that CARD-002 does not stop MUST post exactly
one session card to every channel FEEDS-010 names, written in the language FEEDS-009 gives each channel, however many
scores the batch holds. The card MUST be built once, when the event arrives, from the batch and from the player's
records, the boards and the standings as they stand then, and only its writing MUST repeat per language. A score of
the batch whose chart is not in the mix's catalog, or on which the player then holds no record with a score, MUST be
left off the card: no row, count, level line, weekly or Daily Step line, reclear mark or folder line reads it. A card
once posted MUST stay as it went: nothing PIU Scores does later, an undo of its session included, edits or removes it.

#### Scenario: an import of thirty passes
- **GIVEN** public PlayerOne is a member of Example Crew, whose channel is registered, and their import passed 30 charts
- **WHEN** the import's highlights are captured
- **THEN** Example Crew's channel receives one card for the import
- **AND** its header reads "passed 30 charts"

#### Scenario: an import undone after its card
- **GIVEN** public PlayerOne's import posted a session card to Example Crew's channel
- **WHEN** PlayerOne undoes that import
- **THEN** the card stays in the channel as it was posted

### Requirement: CARD-002 When a batch posts a session card, and when it posts none
Whether a batch posts its session card MUST be as the table says; any other announced and captured batch posts one
(CARD-001).

| Case | Session card |
|---|---|
| a quiet announcement: a sitting whose last play was more than a day before it closed (see PLAYAPI-019) | none; the batch is still captured (see HILITE-001) |
| every score of the batch is left off the card (CARD-001), an announcement with no score changes among them, after an undo, deleted best scores or withdrawn broken bests (see BATCH-001) | none |
| the player is a member of no community with a registered channel (see FEEDS-010) | none |
| the player's account cannot be found, or a read the card is built from fails: the player's records, the batch's charts or their scoring levels, the co-op ratings, the player's records on other mixes, the folder counts, or the player's communities and their channels | none for that batch |
| the weekly board, the Daily Step board or the Hardmode switch cannot be read | the card posts without what it could not read (CARD-007, CARD-008, CARD-018) |
| capture failed to write and published no event (see HILITE-003) | none |
| a channel that cannot be reached | that channel alone goes without (see BOT-022, FEEDS-016) |
| where the bot's token is not set (`Discord:BotToken`, see BOT-002) | none |
| typed scores still waiting in their score batch | posts once the batch is announced (see BATCH-003) |
| a save that is neither a New Pass nor an Upscore, or a letter grade on a mix with legacy scoring | none, as it is never announced (see BATCH-001, BATCH-002) |
| a score batch a restart lost (see BATCH-010) | none, ever |
| an official import that failed after saving | one card for what it saved (see BATCH-009) |
| an official import a restart cut short | one card once its run is recovered and announced, without the titles the official site showed (see IMPHIST-008, IMPHIST-010) |
| an official import that changed no score | no session card; the titles with no requirement it added post a titles card (see BATCH-008, CARD-019) |
| Rebuild Latest Sessions (see BATCH-014) | each player's latest stored session posts its card again |

#### Scenario: a week-old backlog
- **GIVEN** a tool posts PlayerTwo's plays from a week ago, two of them New Passes, and PlayerTwo is a member of Example Crew, whose channel is registered
- **WHEN** their sitting closes
- **THEN** no session card is posted to Example Crew's channel

### Requirement: CARD-003 The card's sections, top to bottom
A session card MUST read as the table says, top to bottom, a section with nothing in it left out with its divider,
and MUST wear the mix's own accent color (see BOT-017).

| Section | What it holds |
|---|---|
| Header | CARD-004 |
| Stats | CARD-005 |
| Achievements | CARD-006, CARD-007, CARD-008 |
| Highlighted rows | CARD-009 to CARD-012 |
| More scores, then Co-Op | CARD-013 |
| The "+{n} more" line | CARD-014 |
| The folder line, after a divider | CARD-016 |
| Footer | the mix's logo (see BOT-018), then "{mix} · PIU Scores", and " · \* = reclears" after it when CARD-015 asks |
| Link | "See more" (CARD-017) |

#### Scenario: a Phoenix 2 card's color
- **GIVEN** PlayerThree's batch is on Phoenix 2
- **WHEN** its card is posted
- **THEN** the card wears Phoenix 2's accent color, its footer reading Phoenix 2's logo, then "Phoenix 2 · PIU Scores"

### Requirement: CARD-004 The header
The header MUST carry the player's avatar beside a first line of "[{mix}] " - on every mix but Phoenix, which has
none - the player's username in bold, " — " and the batch's counts from the table, and under it a line spanning the
batch's levels: each of the mix's singles and doubles types (S and D, or S and HD on Rise) as its lowest and highest
level joined by "–", a type at one level written once, the types joined by " · ", then "CO-OP" when the batch holds a
co-op chart; with no such chart and no singles or doubles the line MUST be left out. A score whose record is broken
MUST count in neither passes nor upscores.

| The batch's scores whose record is a pass | Counts |
|---|---|
| New Passes and Upscores | "passed {passes} · upscored {upscores}" |
| New Passes only | "passed 1 chart", or "passed {n} charts" |
| Upscores only | "upscored 1 chart", or "upscored {n} charts" |
| none | "updated 1 chart", or "updated {n} charts", counting every score on the card |

#### Scenario: a mixed Phoenix 2 batch
- **GIVEN** PlayerFour's Phoenix 2 batch passes an S18 and an S22, upscores a D20 and passes a 2-player co-op chart
- **WHEN** its card is posted
- **THEN** the header reads "[Phoenix 2] **PlayerFour** — passed 3 · upscored 1"
- **AND** the line under it reads "S18–S22 · D20 · CO-OP"

### Requirement: CARD-005 The stats lines
The stats section MUST hold one line for each rating and Hardmode milestone the event carries (see HILITE-015), in the
event's order, as the table says, and nothing for any other milestone. Pools and their rise MUST be written as whole
numbers, rounded, and competitive levels with two decimals, each in the number format of the channel's language. On a
mix that plays by Phoenix 2's PUMBILITY rules, when the batch's PUMBILITY rose into a higher level of the PUMBILITY
level ladder (see TITLE-005) and the batch completed none of the [P.B] gem titles, the PUMBILITY line MUST end with
" · 🆙 " and the crossing in bold, naming the gem once when the crossing stays inside it, as in "GOLD LV.2 → LV.4",
each level in full when the gem changed, and only the level reached when the pool stood below the first gem; on
Phoenix 2 the combined Hardmode line MUST do the same when that pool rose into a higher level without crossing one of
its [P.B] rungs, which take lines of their own (CARD-006).

| Milestone | Line |
|---|---|
| PUMBILITY | "📈 **PUMBILITY** {old} → **{new}** (+{rise})" |
| Singles PUMBILITY, Doubles PUMBILITY | "📈 **PUMBILITY (S)** …" and "📈 **PUMBILITY (D)** …", the same way |
| Hardmode, Hardmode Singles, Hardmode Doubles | "💀 **Hardmode** …", "💀 **Hardmode (S)** …" and "💀 **Hardmode (D)** …", the same way |
| Official PUMBILITY board | "🌐 **{board}** ~#{old} → ~#{new}", or "🌐 **{board}** — now ~#{new}" when the player held no place on it before; the board's name, PUMBILITY, PUMBILITY Singles or PUMBILITY Doubles, reads the same in every language |
| Singles competitive, Doubles competitive | "📈 **Singles competitive** {old} → **{new}**", and "📈 **Doubles competitive** …" the same way |

#### Scenario: a PUMBILITY rise inside one gem
- **GIVEN** PlayerFive's Phoenix 2 batch raised their PUMBILITY from 15,318.4 to 15,652.7, from GOLD LV.2 to GOLD LV.4, and completed no title
- **WHEN** its card is posted to a channel registered in English
- **THEN** the stats line reads "📈 **PUMBILITY** 15,318 → **15,653** (+334) · 🆙 **GOLD LV.2 → LV.4**"

### Requirement: CARD-006 The achievements lines
The achievements section MUST list, in the table's order, every line its rows give for the batch, with no cap on
titles, each folder written as its difficulty, each percent cut to a whole number, and each title and rung written in
brackets unless its name already starts with one.

| Order | Line | For |
|---|---|---|
| 1 | "🏅 **[{title}]** completed" | each Title completed milestone the event carries, in its order (see HILITE-021) |
| 2 | "💀 **[{rung}]** reached on Hardmode" | on Phoenix 2, each rung of the PUMBILITY title ladders (see TITLE-004) a Hardmode pool crossed in the batch: the combined pool's [P.B] rungs, then the singles pool's, then the doubles pool's, each lowest first |
| 3 | "📈 {folder} **{tier}** at {grade}", or "🎉 {folder} **{tier}** at {grade} 🎉" when the folder is passed in full | each Folder milestone (see FOLDER-009): its tier as a percent and its folder grade as a letter, each written "{from} → {to}" when it climbed and once when it did not, " at {grade}" left out for a folder with no grade |
| 4 | "🎉 {folder} **All passed!**", "🏆 {folder} **All {grade} or better**" with the grade as a letter, or "🏆 {folder} **All {plate} or better**" with the plate in the mix's art | each Folder Lamp (see FOLDER-010) |
| 5 | the weekly lines | CARD-007 |
| 6 | the Daily Step line | CARD-008 |
| 7 | "🏅 [{title}] {from}% → **{to}%**" | the first three titles of the event's title progress (see HILITE-021), in its order |
| 8 | "💀 Hardmode [{rung}] {from}% → **{to}%**" | on Phoenix 2, each Hardmode pool whose progress toward the rung above where it ended, as the Sessions page's Hardmode ladders show it (see HARDMODE-017), rose by a whole percent |

#### Scenario: five rungs in one batch
- **GIVEN** PlayerSix's import completes `[D] INTERMEDIATE LV.1` through `[D] INTERMEDIATE LV.5`
- **WHEN** its card is posted
- **THEN** the achievements section opens with five "completed" lines, LV.1 first

### Requirement: CARD-007 The weekly lines
For each chart of the batch on the mix's current weekly board where the player holds a place, a line
"🏆 **#{place}** on {song} {difficulty} weekly" MUST be listed, the place as the board's card places it (see
WEEKLY-009), at most four, highest level first. A single MUST be left out when its level is more than five below the
player's singles competitive level as it stands when the card is posted, and a chart of the type that fills the mix's
Doubles folder (see RATING-003) more than five below their doubles level; any other chart MUST always be kept. When
the board cannot be read the card MUST post without the weekly lines.

#### Scenario: a place far below the player's level
- **GIVEN** PlayerSeven's singles competitive level is 22, and their batch holds 3rd place on this week's S21 and on this week's S16
- **WHEN** its card is posted
- **THEN** the S21 has a weekly line
- **AND** the S16 has none

#### Scenario: a half-double far below the player's level on Rise
- **GIVEN** PlayerTwenty's Rise doubles competitive level is 22, and their batch holds 3rd place on this week's Rise HD21 and on this week's Rise HD16
- **WHEN** its card is posted
- **THEN** the HD21 has a weekly line
- **AND** the HD16 has none

### Requirement: CARD-008 The Daily Step line
When the batch holds a score on today's Daily Step chart and the player has a standing on that board (see DAILY-014),
the card MUST carry "🏆 **#{place}** on {song} {difficulty} Daily Step", reading "Daily Step (Limbo)" on Limbo Day,
whatever the chart's level against the player's; otherwise, or when the board cannot be read, it MUST carry no Daily
Step line.

#### Scenario: second on Limbo Day
- **GIVEN** today is Limbo Day on Phoenix, and PlayerEight's batch holds a score on today's chart that places them 2nd
- **WHEN** its card is posted
- **THEN** the card's Daily Step line names their 2nd place and ends "Daily Step (Limbo)"

### Requirement: CARD-009 Which scores take the highlighted rows
A score MUST count as highlighted when it carries a highlight (see HILITE-004) or is the batch's biggest gain
(CARD-010). The batch's scores MUST be ranked highlighted first, then every type but co-op before co-op, then by
level, scoring level (see SCLVL-008) and the player's record, each highest first. The highlighted rows MUST be the
first ten highlighted scores in that order, as far as the room CARD-014 leaves allows; when fewer than five are
highlighted, the best unhighlighted scores in the same order MUST fill the rows up to five, carrying no caption. The
first five rows shown MUST carry their song's jacket and the rest MUST NOT.

#### Scenario: one highlighted score among many
- **GIVEN** PlayerNine's batch holds eight scores, one of them a PUMBILITY top 50 on a D20 and the rest unhighlighted singles from S15 to S21
- **WHEN** its card is posted
- **THEN** the D20 leads the highlighted rows with its caption
- **AND** the S21, S20, S19 and S18 follow with their jackets and no caption

### Requirement: CARD-010 The biggest gain of the session
The score of the batch, on a chart that is not a ghost (see GHOST-006), whose record is not broken and that rose the
most above the score it was raised from - an
Upscore's, or, in a session announced again by Rebuild Latest Sessions, a New Pass's (see BATCH-014) - MUST be the
batch's biggest gain when it rose by 10,000 or more; with ties the first in the batch's order wins. It MUST count as
highlighted (CARD-009) even with no highlight of its own, and its caption MUST end "💥 Biggest gain of the session".

#### Scenario: a gain just short
- **GIVEN** PlayerTen's batch holds one Upscore, on an S19 from 930,500 to 940,000, with no highlight
- **WHEN** its card is posted
- **THEN** no row carries "Biggest gain of the session"

### Requirement: CARD-011 How a score row reads
Every row MUST show the chart's difficulty, the song and the player's record on the chart as it stands when the card
is posted: its score in bold, with digit grouping in the server's own number format whatever the channel's language,
its letter grade on the mix's ladder, in its broken version when the record is, and its plate when it has one, both in the
mix's own art (see BOT-018). An Upscore MUST add its rise over the score it was raised from as "(+{rise})", written the
same way, and when the grade it was raised from differs, that grade and " →" before the record's grade. On the
highlighted rows the song MUST be linked to the chart's id address (see CPAGE-005) and bold when the row carries a
caption; on the More scores and Co-Op rows it MUST be plain. Rows MUST read as the table says.

| Row | Reads |
|---|---|
| a New Pass among the highlighted rows | its difficulty and its song on the first line; its score, grade and plate on the next; then its caption (CARD-012) |
| an Upscore among the highlighted rows | its difficulty, its song, its score, its rise, its grade and plate on one line; then its caption |
| a More scores or Co-Op row | "{difficulty} {song} — **{score}**", then its rise, grade and plate, on one line |

#### Scenario: an Upscore across a grade
- **GIVEN** PlayerEleven's Phoenix batch holds one score, an Upscore on a D22 from 945,000, an AA+, to 953,340, an AAA
- **WHEN** its card is posted
- **THEN** its one row reads the difficulty, the linked song, "**953,340** (+8,340)", the AA+ grade and "→", then the AAA grade

### Requirement: CARD-012 What a highlighted row's caption says
A row among the highlighted rows that carries a highlight, or is the biggest gain (CARD-010), MUST carry a caption
under it: one part for each highlight and detail of the table it holds, in the table's order, joined by " · ". Any
other row MUST carry no caption, whatever details its score holds.

| Highlight or detail | Part |
|---|---|
| PUMBILITY top 50 (see HILITE-005) | "👑 #{rank} in your PUMBILITY", or "👑 PUMBILITY top 50" when no rank is carried |
| Hardmode fifty (see HILITE-014) | "💀 #{slot} in your Hardmode", or "💀 Hardmode fifty" when no slot is carried |
| Top scores among peers (see HILITE-007), the record a Perfect Game and more than one of the peer scores (see HILITE-006) a Perfect Game | "📊 PG · {Perfect Games − 1} of {peer scores − 1} peers have it" |
| Top scores among peers, any other standing | "📊 #{higher scores + 1} of {peer scores} peers" |
| Top scores among peers, no standing carried | "📊 Top scores among peers" |
| Folder debut (see HILITE-009) | "🆕 " and "First", "Second" or "Third" with the chart's type and level, such as "🆕 First D24", or "🆕 Folder debut" when no ordinal is carried |
| Nearly complete folder (see HILITE-008) | "📁 Nearly complete folder" |
| Raised competitive level (see HILITE-012) | "⬆ Raised competitive level" |
| Official board placement (see HILITE-010), when its place is carried | "🌐 ~#{place} on the official board" |
| attempts before the clear (see HILITE-011), when there were any | "🎯 Cleared on attempt {attempts + 1}" |
| the biggest gain (CARD-010) | "💥 Biggest gain of the session" |

#### Scenario: a Perfect Game few peers share
- **GIVEN** PlayerTwelve's Perfect Game on an S20 earns Top scores among peers, with 38 peer scores of which 9 are a Perfect Game, their own among them
- **WHEN** its card is posted
- **THEN** its caption reads "📊 PG · 8 of 37 peers have it"

### Requirement: CARD-013 More scores and Co-Op
After the highlighted rows, "More scores" MUST list the batch's scores of every type but co-op that the highlighted
rows did not take, by level, scoring level and the player's record, each highest first, at most ten; then "Co-Op" MUST
list the co-op scores they did not take, by the highest of the chart's stored co-op ratings, one per player part (see
TIERS-023), a chart with none reading as 0, then by the player's record, each highest first, at most five, each list
as far as the room CARD-014 leaves allows. Each list MUST be headed by its label, and a list with no row MUST be left
out with it.

#### Scenario: seven co-op charts
- **GIVEN** PlayerThirteen's batch passes seven co-op charts and nothing else, so five of them take the highlighted rows
- **WHEN** its card is posted
- **THEN** "Co-Op" lists the other two

### Requirement: CARD-014 Rows fill the room the rest leaves
The header, the stats, the achievements and the folder line MUST NOT be cut to make room for score rows: the
highlighted rows, then More scores, then Co-Op, MUST fill only what is left of the card's length, each stopping at its
first row that does not fit while the next still fills what is left, and a score whose row does not fit MUST be
counted rather than moved to another list. Every score of the batch not shown in a row MUST be counted on one line
after them, "+{n} more: " and the hidden charts' difficulties as text joined by ", ", highest level first, a difficulty
hidden more than once written "{difficulty} ×{count}", and hidden co-op charts last as "CO-OP ×{count}".

#### Scenario: a returning player's import
- **GIVEN** PlayerFourteen's import holds 80 New Passes on singles and doubles, none of them highlighted, and the highlighted rows and More scores show 15 of them
- **WHEN** its card is posted
- **THEN** the line after More scores begins "+65 more: " and goes on with the other charts' difficulties
- **AND** the folder line still closes the card

### Requirement: CARD-015 A pass carried over from another mix wears an asterisk
A New Pass whose record is not broken MUST be marked with a trailing "\*" after its song on its row when the player
holds a record that is not broken on the same chart on another Phoenix-scored mix of the same platform, pad or
keyboard, or, on any mix but XX, a best XX attempt on it that is not broken. An Upscore MUST NOT be marked, and the
footer MUST add " · \* = reclears" only when a marked row is shown.

#### Scenario: a reclear hidden in the count
- **GIVEN** PlayerFifteen's Phoenix 2 batch holds a New Pass on a D21 they passed on Phoenix, and the D21 falls into the "+{n} more" line
- **WHEN** its card is posted
- **THEN** the footer carries no "\* = reclears"

### Requirement: CARD-016 The folder line
The card MUST close its sections with one line for the folders in which the batch holds New Passes whose record is not
broken, co-op and ghost charts (see GHOST-002) aside: the six folders with the most such passes, a tie going to the higher level, written highest
level first and singles before doubles at one level, each as its difficulty and "{passes}/{charts}" - the player's
records in the folder that are not broken over the charts the mix holds there - joined by " · ". A batch with no such
pass MUST carry no folder line.

#### Scenario: two folders
- **GIVEN** PlayerSixteen's batch passes three D23 charts and one S21 for the first time, and they now hold passes on 31 of the mix's 58 D23 charts and 40 of its 97 S21 charts
- **WHEN** its card is posted
- **THEN** the folder line names D23's difficulty with "31/58" first, then " · " and S21's with "40/97"

### Requirement: CARD-017 See more opens the session
A public player's session card MUST carry one link button, "See more", opening their Sessions page on the site's
address at `/Player/{id}/Sessions?session={session}` for the batch's stored session (see SESSION-004), or at
`/Player/{id}/Sessions` when the batch has none; a session undone since opens as SESSION-005 says.

#### Scenario: following the card
- **GIVEN** public PlayerSeventeen's import posted a card to Example Crew's channel
- **WHEN** a member presses "See more"
- **THEN** PlayerSeventeen's Sessions page opens on that import's session

### Requirement: CARD-018 Hardmode rides the card only for a player who turned it on
The card MUST read the player's Hardmode switch - Hardmode being PUMBILITY over the week's Hardmode charts (see
HARDMODE-002) - which is off until they turn it on (see HARDMODE-014), when the card is posted (see HARDMODE-015).
With the switch off, or when it cannot be read, the card MUST leave out every Hardmode stats line, rung line and
progress line and the Hardmode part of every caption, and a score whose only highlight was Hardmode fifty MUST be
ranked as unhighlighted, so it takes a highlighted row only to fill the rows up to five (CARD-009); the card itself
MUST still post, and a card already posted MUST NOT change when the switch does.

#### Scenario: a skull-only score with the switch off
- **GIVEN** PlayerEighteen has Hardmode off, and their batch's only highlighted score is a Hardmode fifty on an S16, beside six unhighlighted scores at S18 and above
- **WHEN** its card is posted
- **THEN** the S16 takes no highlighted row
- **AND** no line of the card mentions Hardmode

### Requirement: CARD-019 The titles card
For a public player, each `NewTitlesAcquiredEvent` (see TITLE-014) MUST post a titles card to every channel FEEDS-010
names, in the language FEEDS-009 gives, holding one line "🏅 **[{title}]** completed" per title it names, in name
order, under a header of the player's avatar, "[{mix}] " on every mix but Phoenix, the player's username in bold,
" — " and "1 title" or "{n} titles", counting every title of the event. It MUST wear the session card's accent color
and footer, without the reclears note, and its "See more" link MUST open `/Player/{id}/Sessions`. A titles card MUST
hold at most twenty lines; past twenty the titles MUST go on as many further cards as they need, in order, each with
the same header. An event with no titles MUST post nothing.

#### Scenario: a badge from an import that changed no score
- **GIVEN** public PlayerNineteen is a member of Example Crew, whose channel is registered, every score on their Phoenix 2 account is already their record, and the official site now shows `DIAMOND MEMBER`, which they did not hold
- **WHEN** their import's titles are announced
- **THEN** Example Crew's channel receives one titles card headed "[Phoenix 2] **PlayerNineteen** — 1 title"
- **AND** its one line reads "🏅 **[DIAMOND MEMBER]** completed"
