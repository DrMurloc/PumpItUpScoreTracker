---
prefix: QUAL
claims:
  routes: ["/Tournament/{TournamentId:guid}/Qualifiers", "/Tournament/{TournamentId:guid}/Qualifiers/Admin"]
  api: ["GET Tournament/{tournamentId:guid}/Qualifiers/Submit", "GET Tournament/{tournamentId:guid}/Admin"]
  discord: [qualifier new challenger post, qualifier place change post]
---
# Qualifiers - a tournament's qualifier board, submissions and organizer screen

## Purpose

A tournament can run qualifiers: a pool of charts, a count of how many of a player's best charts add up to their
total, a way of rating each chart's score, and an optional cutoff. Its board at `/Tournament/{id}/Qualifiers` shows
anyone the standings and the pool, and lets players post a score with a photo of the result screen, signed in or not;
a signed-in player can also have their official imports post qualifier scores for them. The PIU Scores bot announces
newcomers and place changes in the tournament's Discord channel; Discord's own behavior is not described here. The
tournament's organizers and the maintainer review photos, clear duplicate entries and delete entries on
`/Tournament/{id}/Qualifiers/Admin`. Who holds a role on a tournament belongs to the tournaments spec (see TOURN-001),
and what an official import reads to the imported-scores spec (see IMPMAP-013).

## Requirements

### Requirement: QUAL-001 A tournament's qualifier setup
A tournament's qualifiers MUST run on its stored setup, as the table says, and that setup MUST NOT be changed by any
page. A tournament with no stored setup MUST run on a fixed default: six fixed Phoenix charts, best 2 counting, the
default scoring (see QUAL-004), no cutoff and a fixed announcement channel.

| Setting | What it decides |
|---|---|
| Mix | the mix the pool's charts, grades and suggestions are read on; Phoenix when unset |
| Charts | the pool, when All charts is off |
| All charts | when on, the pool is every chart of the mix |
| Best-of count | how many of a player's charts make their total |
| Scoring | how a chart's score is rated (see QUAL-004) |
| Cutoff | when the qualifiers close (see QUAL-003); none means they never close |
| Announcement channel | where the bot's posts go (see QUAL-016, QUAL-017) |

#### Scenario: a tournament with no setup
- **GIVEN** a tournament has no stored qualifier setup
- **WHEN** a visitor opens its qualifier board
- **THEN** the pool shows six Phoenix charts and reads "Best 2 of 6 count"

### Requirement: QUAL-002 The board is open to everyone
`/Tournament/{id}/Qualifiers` MUST show anyone, signed in or not, the standings (see QUAL-005), the pool (see
QUAL-007) and how the qualifiers are scored, headed "Qualifiers · {mix}" over the tournament's name, with the page
title "{name} Qualifiers Leaderboard". The tournament's name MUST be the name `GET api/tournaments` lists the id under
(see TOURN-008), a March of Murlocs board's included, and "Qualifiers" when that listing does not hold the id - an
unlisted tournament, or an id no tournament has; a rename MUST show within an hour. An all-zero id MUST send the
visitor to `/`. Under "How this is
scored" the board MUST read "Your best {n} charts are added together. A harder chart is worth more at the same
grade." with the best-of count, then "Scores you type in need a photo; scores imported from the official site don't.
Photos go to the organizers only.", whatever the scoring.

#### Scenario: a signed-out visitor
- **GIVEN** a tournament's pool holds Napalm D22 and Bad Apple S20, and two players hold places
- **WHEN** a visitor who is not signed in opens its qualifier board
- **THEN** both players' rows and both charts are shown

### Requirement: QUAL-003 Open, closed and the countdown
The qualifiers MUST be closed once their cutoff has passed and open otherwise. An open board MUST show "Open" and,
when it has a cutoff, "Closes in" with the time left when the page is drawn - "{d}d {h}h" from one day out, "{h}h
{m}m" inside the last day - in one of three colors: for more than 14 days left, for more than 7, and for 7 or
fewer. A closed board MUST show "Closed" and "Qualifiers are closed.", followed by "You finished {place} of {field}."
for a signed-in player who holds a place, and MUST NOT offer a way to post a score or the auto-submit switch.

#### Scenario: after the cutoff
- **GIVEN** a tournament's cutoff passed yesterday, and PlayerOne is signed in, 4th of 9
- **WHEN** PlayerOne opens the qualifier board
- **THEN** it reads "Qualifiers are closed. You finished 4 of 9."
- **AND** no button to post a score is shown

### Requirement: QUAL-004 How a chart is rated and a total is made
Each score on a pool chart MUST be rated by the tournament's scoring as the table says, its name read in any letter
case - plate and stage break play no part - and a player's total MUST add up the ratings of their best-of count of
pool charts, highest rated first, or, under Fungpapi, MUST be that sum divided by the best-of count however many charts
the player has posted. A score on a chart outside the pool MUST count for nothing.

| Scoring | A chart's rating |
|---|---|
| Score | the score itself |
| Competitive Level, Fungpapi | the chart's level + (score − 965,000) ÷ 17,500 |
| Storm | as the default, with the grade multiplier for B 0.6, C 0.4, D 0.2 and F 0 |
| any other name (the default) | the chart's Phoenix PUMBILITY base at its level (see PMBCALC-001), 0 below level 10, times a grade multiplier (see PMBCALC-002) read on the Phoenix ladder (see PSCALC-002) that slides evenly from the grade the score reached to the next grade's, a score of 1,000,000 taking SSS+'s |

#### Scenario: a Competitive Level rating
- **GIVEN** a tournament scored by Competitive Level
- **WHEN** PlayerTwo posts 982,500 on Napalm D22
- **THEN** that chart's rating is 23.00

#### Scenario: Fungpapi with one chart of three
- **GIVEN** a tournament scored by Fungpapi with a best-of count of 3
- **WHEN** PlayerThree's only posted chart is rated 24.00
- **THEN** PlayerThree's total is 8.00

### Requirement: QUAL-005 The standings
"Standings" MUST list every entry holding at least one score, highest total first, numbered 1, 2, 3 with no place
shared, each row with the entrant's name, a chip for each counting chart - at most 8, then "+{n}" for the rest -
and the total; the signed-in player's own row MUST be marked. Opening a row MUST show each counting chart's jacket,
song, difficulty, grade, score and rating. Entrants whose entry holds no score MUST be named below the ladder,
"registered — no score posted yet", and hold no place. Totals and ratings MUST print as whole numbers with
separators under Score scoring and with two decimals under every other scoring.

#### Scenario: an entry whose scores were all removed
- **GIVEN** an organizer removed every score from PlayerFour's entry
- **WHEN** a visitor opens the board
- **THEN** PlayerFour is named under "registered — no score posted yet" with no place

### Requirement: QUAL-006 Your standing
On an open board, a signed-in player holding a place MUST see their place, "of {n}" counting every entry including
those with no score, their name, their total, "Need {gap} to pass {name}" naming the entrant one place above and the
difference in totals - or "Leading the field" in 1st - and "Post a score". Anyone else on an open board MUST see "Pick
a chart below, then post a score with a photo. You don't need an account — a name is enough." and "Submit
qualifier".

#### Scenario: fourth of five
- **GIVEN** PlayerFive is signed in, 4th of 5 with 1,206.89, and PlayerSix is 3rd with 2,348.19
- **WHEN** PlayerFive opens the board
- **THEN** their panel reads 4, "of 5", 1,206.89 and "Need 1,141.30 to pass PlayerSix"

### Requirement: QUAL-007 The pool and its states
"The charts" MUST show every pool chart, lowest level first and then by chart type, under "Best {n} of {m} count",
each card with its jacket, difficulty and song name, the viewer's counting score on it - grade, score and rating -
or "No score yet", and its state from the table. A card MUST open the chart details dialog on the tournament's mix
(see DETAILS-001), its video set to start at once (see VIDEO-004). The legend MUST name only the states some card on
screen shows.

| A chart that | State | In the legend |
|---|---|---|
| is one of the viewer's counting charts | Counting | Counting toward your total |
| is suggested to the viewer (see QUAL-008) | Suggested | Suggested next |
| is anything else, a chart the viewer posted that does not count included | Not played | Not played |

#### Scenario: a posted chart outside the best-of count
- **GIVEN** a best-of count of 2, and PlayerOne has posted three pool charts
- **WHEN** PlayerOne opens the board
- **THEN** the lowest-rated of the three reads "Not played" with "No score yet"

### Requirement: QUAL-008 Suggested charts
A signed-in player's board MUST suggest two sets of pool charts, leaving out every chart they have posted: the next
chart up the pool's order (level, then chart type) from each pool chart they posted at SSS or above on the
tournament's mix, except when the pool is every chart; and, of the pool charts whose predicted score is above the AA
line, the best-of count their predicted score would rate highest. A predicted score MUST be the player's best score on that chart on the
tournament's mix or, without one, their average best score on that level and chart type when they hold ten or more
there, and otherwise none. A visitor who is not signed in MUST NOT be suggested anything.

#### Scenario: the next rung after an SSS
- **GIVEN** a pool of S20, S21 and S22, and PlayerTwo has posted an SSS on S21 and nothing else
- **WHEN** PlayerTwo opens the board
- **THEN** S22 reads "Suggested"

### Requirement: QUAL-009 Who posts under which name
A signed-out visitor MUST enter a qualifier under a name they type - "Username", up to 32 characters - and "Submit
qualifier" MUST stay off until a valid name is typed. A signed-in player MUST post under their entry's name while it
holds a place, and their account name otherwise, without typing one. An entry made by a signed-in player MUST be
changed only by that player, and a submission that would change another player's entry MUST be refused with "That
score didn't save. Try again."

#### Scenario: a signed-out visitor with no name
- **GIVEN** a visitor who is not signed in opens an open board
- **WHEN** they leave "Username" empty
- **THEN** "Submit qualifier" stays off

### Requirement: QUAL-010 The submit dialog takes a photo, then a score
"Post a score" or "Submit qualifier" MUST ask "Which chart did you play?" from the pool in its order, and the chosen
chart MUST open the submit dialog: "1. Photo of the result screen", then "2. Score". A submission MUST take a photo,
picked from PNG, GIF and JPEG files, up to a size limit, and its button MUST read as the table says. When the player
already has a counting score on the chart, the dialog MUST say "You already have {grade} {score} here. Submitting
replaces it."

| The dialog holds | The button |
|---|---|
| no photo | "Add a photo to submit", off |
| a photo, but no score | "Enter a score", off |
| a photo and a score | "Submit score" |

| Case | What happens |
|---|---|
| a photo over the size limit | refused with a message saying it is too large |
| a photo that fails to upload | "The photo didn't upload. Try again." |
| a saved submission | "Saved. Your placing has already moved."; the board reloads |
| a submission that fails | "That score didn't save. Try again." |

#### Scenario: a score with no photo
- **GIVEN** PlayerThree has typed 975,000 in the submit dialog
- **WHEN** no photo has been added
- **THEN** the button reads "Add a photo to submit" and is off

### Requirement: QUAL-011 Typed score or judgements
The dialog MUST offer "Type the score", a score from 0 to 1,000,000 that counts once it is above 0 and reads "That
reads as {grade}.", or "Enter judgements" from an XX result screen, converted as the table says. A typed score or a
converted one MUST still need its photo (see QUAL-010).

| Result screen field | What it becomes |
|---|---|
| Perfect, Great, Good, Bad, Miss, Max combo | each count, 0 to 9,999 |
| (all six) | a score once the five judgments add up to 1 to 9,999 notes and the max combo is no more than that, "Fill in the six counts" until then |
| the chart's note-count adjustment | added to Perfect and Max combo before converting; the same in every tournament: one chart of the six default pool charts (see QUAL-001) carries 106, every other chart 0 |
| (none) | the Phoenix score from the Phoenix score formula (see PSCALC-001), shown with its grade and plate before submitting, the shown score leaving the adjustment out |

#### Scenario: an XX screen
- **GIVEN** PlayerFour enters 950 Perfect, 30 Great, 10 Good, 5 Bad, 5 Miss and a 900 max combo on a chart with no adjustment
- **WHEN** they submit with a photo
- **THEN** the submission's score is 970,147

### Requirement: QUAL-012 A submission replaces the chart's score
A saved submission MUST replace the entry's score on that chart, higher or lower, with its photo. A submission after the cutoff MUST be refused with "That score didn't save. Try again."

#### Scenario: replacing with a lower score
- **GIVEN** PlayerFive's entry holds 980,000 on Napalm D22
- **WHEN** they submit 960,000 on Napalm D22 with a photo
- **THEN** their Napalm D22 score is 960,000

### Requirement: QUAL-013 Photos are for organizers only
The qualifier board MUST NOT show or carry any submission's photo, to anyone - the photo's own player included -
and photos MUST be shown only on the qualifiers admin (see QUAL-020); the dialog's photo picker MUST say "Result
screen, straight off the cabinet. Only the organizers see it."

#### Scenario: a visitor reads the board
- **GIVEN** PlayerOne's counting chart carries a photo
- **WHEN** a visitor opens the qualifier board
- **THEN** the page carries no link to that photo

### Requirement: QUAL-014 The auto-submit switch
On an open board, a signed-in player MUST see auto-submit's state - "Auto-submit is on. Qualifier scores found in
your imports post here on their own." or "Auto-submit posts qualifier scores it finds in your imports, so you don't
have to enter them twice." - with "Turn off" or "Turn on". Turning it on MUST say "Auto-submit is on. Imports will
post here for you.", turning it off "Auto-submit is off. Imports will no longer post here.", and a change that fails
"That didn't change. Try again in a moment."; a visitor who is not signed in MUST NOT see it.

#### Scenario: turning it off
- **GIVEN** PlayerTwo has auto-submit on for a tournament
- **WHEN** they press "Turn off"
- **THEN** the board says "Auto-submit is off. Imports will no longer post here."
- **AND** their next official import posts nothing to that tournament

### Requirement: QUAL-015 What auto-submit posts
When an official import completes for a player, every tournament they have auto-submit on for - closed ones
included - MUST take each imported score on one of its pool charts that beats the player's score there, or that is
the player's first on that chart, as the table says, whichever mix the import read (see CATALOG-005). A player with
no entry MUST get one under their account name; a tournament where nothing beat MUST NOT be saved.

| `ScoreImportCompletedEvent` field | In the qualifiers |
|---|---|
| `UserId` | the player, and the tournaments they have auto-submit on for |
| `Mix` | not used |
| each of `Scores`, by its `ChartId` | a submission when the chart is in the pool and the score beats the player's; ignored otherwise |
| `Score` | the submission's score, replacing a typed one and its photo when higher |
| `Plate`, `IsBroken` | not used; a broken score is taken like a pass |
| `EventId`, `OccurredAt`, `SchemaVersion`, `Source` | not used |
| (none) | the submission is marked from the official site, carries no photo and is dated when it is saved |

#### Scenario: a lower import
- **GIVEN** PlayerThree has auto-submit on and holds 950,000 on Napalm D22
- **WHEN** an import brings 940,000 on Napalm D22
- **THEN** their Napalm D22 score stays 950,000

#### Scenario: a Rise Arcade play on a chart Phoenix 2 shares
- **GIVEN** PlayerSeven has auto-submit on for a tournament whose pool holds Conflict S20, a chart Phoenix 2 shares with Rise Arcade
- **WHEN** a tool posts PlayerSeven's judged pass on Conflict S20 with `mix` `RiseArcade`
- **THEN** the tournament takes nothing

### Requirement: QUAL-016 The bot welcomes a new challenger
When a player's submission or auto-submitted score gives them a total above zero and they held none before, the bot
MUST post to the tournament's announcement channel "A new challenger approaches! Welcome {name} to the Qualifier
Leaderboard!", the last words a link to the board at the site's address. The post MUST be the same English text in
every locale, and a post that Discord refuses MUST NOT undo the save.

#### Scenario: a first score
- **GIVEN** PlayerSix holds no place on a tournament's board
- **WHEN** they submit their first score with a photo
- **THEN** the bot posts "A new challenger approaches! Welcome PlayerSix to the Qualifier Leaderboard!"

### Requirement: QUAL-017 The bot announces a place change
When a player who already held a place, and has posted at least the best-of count of submissions, ends a submission
or auto-submitted score on a different place - placed among entries with a total above zero, highest first - the bot
MUST post "{name} has progressed to {place} on the Leaderboard!", the last word a link to the board at the site's
address, then a line per counting chart: song, difficulty, score, grade and "({rating} rating)" with at most two
decimals, the difficulty and grade as the bot's emoji (see BOT-018). A place a player moves to because of someone else's submission, a save that keeps the place, and an
organizer's removal (see QUAL-022) MUST NOT be posted. The post MUST be the same English text in every locale, and a
post that Discord refuses MUST NOT undo the save.

#### Scenario: moving down
- **GIVEN** PlayerOne is 2nd with both of a best-of-2 count posted
- **WHEN** they replace one score with a lower one and fall to 3rd
- **THEN** the bot posts "PlayerOne has progressed to 3 on the Leaderboard!"

### Requirement: QUAL-018 Where the bot is off, a submission reads as failed
Where the bot's token is not set (`Discord:BotToken`, see BOT-002), a submission that would be announced (see QUAL-016,
QUAL-017) MUST be saved and MUST say "That score didn't save. Try again."

#### Scenario: a first score with the bot off
- **GIVEN** the bot's token is not set (`Discord:BotToken`), and PlayerTwo holds no place
- **WHEN** they submit their first score with a photo
- **THEN** the dialog says "That score didn't save. Try again."
- **AND** PlayerTwo holds a place on the board

### Requirement: QUAL-019 Who may open the qualifiers admin
`/Tournament/{id}/Qualifiers/Admin` MUST be opened only by the maintainer and by the tournament's Head TO and TOs (see
TOURN-001), and the board MUST show them a "Qualifiers admin" button. Anyone else - an Assistant, another player, a
visitor who is not signed in - MUST see "Only this tournament's organizers can open the qualifiers admin." and nothing
of the field, and MUST NOT be able to delete an entry or a score. A role taken away MUST stop opening the admin within
an hour (see TOURN-009).

#### Scenario: an Assistant
- **GIVEN** PlayerThree is an Assistant on a tournament
- **WHEN** they open its qualifiers admin
- **THEN** it reads "Only this tournament's organizers can open the qualifiers admin."

### Requirement: QUAL-020 The admin's tallies, entries and photos
The qualifiers admin, titled "{name} qualifiers admin", MUST show the tallies and the entries as the table says,
each entry opening to every submission it holds on a pool chart - counting or not - highest rated first, with its
jacket, song, difficulty, grade and score, then "From official" for an imported one or "View photo" for one with a
photo. A photo MUST open with its entrant, song and difficulty and "Only you and other organizers can see this.
Players never see each other's photos." The setup MUST read "Charts in pool", "Counting" as "Best {n}", "Scoring" as
the scoring's name and "Closes" as the cutoff or "No cutoff", and "Player page" MUST lead to the board.

| Part | Shows |
|---|---|
| Entries tally | every entry, with or without a score |
| Scored tally | entries holding a score |
| Photos tally | typed submissions on pool charts |
| Duplicates tally | duplicate groups (see QUAL-021), flagged when there are any |
| Entries list | each entry holding a score, highest total first: name, Account or Anonymous, "{n} charts · {m} photos", total; entries with no score named below, "registered — no score posted yet" |

#### Scenario: an imported score
- **GIVEN** PlayerFour's entry holds an auto-submitted score on Napalm D22
- **WHEN** an organizer opens PlayerFour's row
- **THEN** Napalm D22 reads "From official" with no photo button

### Requirement: QUAL-021 Duplicates
Entries holding a score MUST be grouped as duplicates when their names match once lower-cased, cut to the letters a to
z and the digits 0 to 9 - every other character dropped - and stripped of trailing digits, and the group holds at least
one entry made signed in and one made signed out. Each group MUST list its entries made signed in first, then the earliest first seen, read "Two entries under
{name}. The older one was posted before they signed in — keep the account entry and drop the loose one." naming the
first, mark the first "Keep" and offer "Delete" on the rest. With no group, the admin MUST say "Nothing flagged. Two
entries under similar names show up here so you can drop the stale one."

| Entries | Grouped |
|---|---|
| "Player_One" signed in, "playerone7" signed out | Yes |
| "PlayerOne" signed out, "Player One" signed out | No |
| "PlayerOne" signed in, "PlayerTwo" signed out | No |
| "플레이어하나" signed in, "플레이어둘" signed out | Yes: neither name keeps a character |

#### Scenario: a loose entry beside an account's
- **GIVEN** "Player_One" was made signed in and "playerone7" signed out, both holding scores
- **WHEN** an organizer opens the qualifiers admin
- **THEN** one group lists "Player_One" marked "Keep" and "playerone7" with "Delete"

### Requirement: QUAL-022 Deleting an entry or one score
An organizer MUST be able to delete a whole entry, from its row or its duplicate group, or one score from an open
row, each after a confirmation that names what goes, says "This cannot be undone." and "They can submit again at any
time while qualifiers are open." Deleting MUST say "Deleted." and reload, or "That didn't delete. Try again." Removing
one score MUST keep the rest of the entry and MUST NOT be announced (see QUAL-017).

| Delete | Confirmation | Button |
|---|---|---|
| an entry | "Removing {name} takes their {n} submitted charts and photos off the board.", then each chart with its grade and rating | "Delete entry" |
| one score | "Removing {song} from {name}'s entry takes that score and its photo off the board." | "Remove this score" |

#### Scenario: removing one score
- **GIVEN** PlayerFive's entry holds Napalm D22 and Bad Apple S20
- **WHEN** an organizer confirms "Remove this score" on Napalm D22
- **THEN** PlayerFive's entry holds Bad Apple S20 only
- **AND** the bot posts nothing

### Requirement: QUAL-023 The old qualifier addresses redirect
`GET Tournament/{tournamentId:guid}/Qualifiers/Submit` MUST redirect permanently to
`/Tournament/{tournamentId}/Qualifiers`, and `GET Tournament/{tournamentId:guid}/Admin` permanently to
`/Tournament/{tournamentId}/Qualifiers/Admin`.

#### Scenario: an old submit link
- **GIVEN** a bookmark to a tournament's `/Qualifiers/Submit`
- **WHEN** a visitor follows it
- **THEN** they are sent with a permanent redirect to that tournament's `/Qualifiers`

### Requirement: QUAL-024 Deleting a player's tournament results
When a player deletes their "Tournament results" among their contributions, everything in the table MUST be deleted
for every tournament, and deleting any other kind of contribution MUST leave it in place; their March of Murlocs
sessions MUST stay (see MOM-013). An entry made while signed out belongs to no account and MUST NOT be deleted with a
player's data. What an account purge deletes is PURGE-004's. Every qualifier board MUST stop showing the
player from the next time it is read.

| Deleted | So that |
|---|---|
| every qualifier entry made while signed in | the player leaves every board and qualifiers admin |
| every auto-submit sign-up | their imports post to no tournament |
| every tournament role | they hold no role on any tournament |
| their tournament sessions and those sessions' photo verifications | none is kept |

#### Scenario: deleting tournament results
- **GIVEN** PlayerSix holds a place on one tournament's board and has auto-submit on for it
- **WHEN** they delete their "Tournament results"
- **THEN** the board no longer lists PlayerSix
- **AND** their next official import posts nothing to it
