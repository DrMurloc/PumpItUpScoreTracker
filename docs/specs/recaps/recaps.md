---
prefix: DECK
claims:
  routes: ["/Player/{UserId:guid}/Recap/{Edition}", "/Recap/{Edition}"]
  jobs: [rebuild-recaps]
---
# Recaps - a stretch of a player's Pump It Up, worked out and told back to them

## Purpose

A recap tells a player how a stretch of time went for them: the plays, charts, places and people of it, worked out
from everything PIU Scores holds and kept as a deck of slides at an address of its own. The 2026 recap is one, and a
later one needs only its own time, rules and words. This spec holds what every recap shares: the time it covers, what
counts as a play in it, who has one, when it's worked out and when it's final, who may open it, whose names it shows,
how the deck behaves, the ways that lead to it, and the picture a shared link shows. What the 2026 recap says, and to
whom, is in specs of its own (see Y26-001, Y26TYPE-001, Y26BADGE-001, Y26FEAT-001, Y26FLAG-001, Y26OTHER-001). Which
plays are kept at all is the score history's spec (see HISTORY-001), and the official PIU site's behavior is not
described here.

## Requirements

### Requirement: DECK-001 A recap covers one stretch of time
A recap MUST cover the time the table gives, its first moment included and its last not, on the mixes it names, and
MUST be final from the moment it gives (see DECK-008). What a player holds on the older mixes MUST be read beside them
only where a rule says so.

| Recap | The time it covers | Its mixes | Final from |
|---|---|---|---|
| `2026` | from 05:00 UTC on 1 January 2026 to 05:00 UTC on 1 January 2027, the moment Fall 2026 ends (see SEASON-001) | Phoenix 2, Phoenix, Rise and Rise Arcade | 12:00 UTC on 1 February 2027 |

#### Scenario: the last night of the year
- **GIVEN** PlayerOne passes Slam S18 on Phoenix 2 at 04:30 UTC on 2027-01-01, and another chart at 05:10 UTC
- **WHEN** their 2026 recap is worked out
- **THEN** the pass on Slam S18 is in it
- **AND** the other is not

### Requirement: DECK-002 What counts as a play, and which plays have a date
A play MUST be a play kept on one of the recap's mixes (see HISTORY-001), passed or not, on a chart that isn't a ghost
chart there (see GHOST-002), and MUST be a dated play or one without a date, as the table says. A play with judgments
MUST be a dated play that came with them (see HISTORY-005). A chart MUST count as passed when a play of it, or the
player's record on it (see BEST-001), is a pass. A pass under 100,000 MUST be left out of everything as a typing
mistake, and a fail that low MUST count. Plays MUST be read back to the first day the recap covers, so a number here
can be higher than the same number on the player's page, which starts later (see NUMBERS-001).

| A play that came from | It is |
|---|---|
| an official import, from the recent plays | a dated play: the time it was played |
| an official import, from the best list, kept at the date of its card (see BEST-011) | a dated play: that date |
| `POST api/v2/players/me/plays` | a dated play: its `playedAt`, except what the PIU Scores Watcher read off Rise's song list, which has only the time it was sent (see Y26OTHER-009) |
| an official import, from the best list, kept at the time it was saved, because its card has no date | a play without a date |
| the Record Score form, `POST api/phoenixScores` or a spreadsheet upload | a play without a date |

#### Scenario: a first Phoenix import
- **GIVEN** PlayerTwo's first Phoenix import saves 400 records from cards with no date, and keeps 38 plays from their recent plays
- **WHEN** their recap is worked out
- **THEN** they have 38 dated plays on Phoenix
- **AND** the 400 charts count as passed

#### Scenario: a typing mistake
- **GIVEN** PlayerThree typed a passing 990 on a D20, and an import brought their broken 64,000 on an S24
- **WHEN** their recap is worked out
- **THEN** the D20 is not among the charts they passed
- **AND** the S24 counts as a fail

### Requirement: DECK-003 A session ends after eight hours without a play
A session MUST be a player's dated plays, in the order they were played, until more than eight hours pass between one
and the next. A play without a date MUST belong to no session. A recap goes by when a play was made, so its sessions
can differ from the Sessions page's, which go by when scores arrived (see UNDO-004). A day MUST be the player's own
(see Y26BADGE-009), and a month the one that day is in, except where a rule says otherwise. What the site did MUST have
the date in UTC: when it first saw a player, rated them or ran an import for them, and when it worked out a recap.

#### Scenario: a long night
- **GIVEN** PlayerFour's dated plays are at 19:00 and 23:30 UTC on 2026-10-03, at 06:45 UTC the next morning, and at 15:00 UTC that afternoon
- **WHEN** their recap is worked out
- **THEN** the first three are one session
- **AND** the fourth starts another, because more than eight hours passed
- **AND** the first three are on one day of theirs, 3 October, and the fourth is on the next

### Requirement: DECK-004 Who has a recap
A recap MUST be worked out for every player who has passed a chart on any mix and has a score on one of the recap's
mixes from the time it covers: a dated play made in it, or a score without a date that was saved in it. No other
player SHALL have one, and each player MUST have at most one of each recap, which every working-out replaces whole.

#### Scenario: not one pass
- **GIVEN** PlayerFive has twelve plays on Phoenix 2 this year, every one a fail, and has never passed a chart on any mix
- **WHEN** the 2026 recaps are worked out
- **THEN** PlayerFive has none

#### Scenario: only an older mix
- **GIVEN** PlayerSix uploaded their old XX scores in March 2026 and holds nothing else
- **WHEN** the 2026 recaps are worked out
- **THEN** PlayerSix has none

### Requirement: DECK-005 `rebuild-recaps` works everybody out every day
Where recurring jobs are not parked (`PreventRecurringJobs`), `rebuild-recaps` MUST run every day at 11:45 UTC, after
the day's account purge (see PURGE-002), and MUST work out again, from everything stored, the recap of every player
DECK-004 names, for every recap that isn't final. A player it no longer names MUST lose theirs. The first run after a
release that changes a recap's rules MUST choose every type and kind of year anew (see Y26TYPE-008, Y26TYPE-018). The
run MUST read scores and official boards a little at a time, save a few recaps at a time, and rest after each piece as
long as the piece took, so that other work gets through. One that fails or that a restart cuts off MUST leave every
recap it hasn't saved as it was, and the next one MUST start from the beginning.

#### Scenario: a corrected level
- **GIVEN** a chart PlayerSeven passed has had its level corrected from 21 to 22, and PlayerSeven has played nothing since
- **WHEN** `rebuild-recaps` runs
- **THEN** their recap counts that pass at level 22

#### Scenario: a restart in the middle of a run
- **GIVEN** `rebuild-recaps` has read scores since 11:45 UTC and hasn't saved a recap yet
- **WHEN** the site restarts at 11:52
- **THEN** every recap reads as it did before the run
- **AND** the next day's run works everybody out again

### Requirement: DECK-006 One run at a time, and never an older recap over a newer one
Everybody's recaps MUST be worked out one run at a time: while one works, the next MUST wait until it's done. A
player's own recap (see DECK-021) MUST NOT wait for a run: until that run has compared everybody, theirs is compared
with what the run before found, and it MUST be worked out once more when the run is done. A run MUST NOT save a
player's recap over one that was worked out from newer scores.

#### Scenario: an import during the daily run
- **GIVEN** `rebuild-recaps` began at 11:45 UTC and reads everybody's scores until 12:00, and PlayerEight's import saves three new passes at 11:46
- **WHEN** both have finished
- **THEN** PlayerEight's recap holds the three passes
- **AND** it compares them with everybody as that run found them

#### Scenario: before the daily run is done
- **GIVEN** `rebuild-recaps` began at 11:45 UTC and reads everybody's scores until 12:00, and PlayerEight's import saves three new passes at 11:46
- **WHEN** a minute has passed since the import's ratings were saved
- **THEN** their recap holds the three passes
- **AND** it compares them with everybody as the run of the day before found them

### Requirement: DECK-007 A recap that can't be worked out keeps the one before
A player's recap that can't be worked out MUST stay as it was, and MUST NOT stop anybody else's, nor the import, the
announcement or anything else that set it off.

#### Scenario: a failure in the daily run
- **GIVEN** PlayerNine has a recap from Monday, and theirs fails in Tuesday's run
- **WHEN** Tuesday's run ends
- **THEN** PlayerNine's recap reads as it did on Monday
- **AND** everybody else's is Tuesday's

### Requirement: DECK-008 A final recap never changes again
From the moment DECK-001 gives, a recap MUST NOT be worked out again and MUST NOT be made for a player who has none,
whatever sets it off: an import, a typed score, an undo, or `rebuild-recaps`, run by hand or not. A run that began
before that moment MUST finish. What was kept to compare others with (see DECK-021) MUST be deleted. Only a deletion
MUST reach a final recap (see DECK-009). Whose names it shows MUST still follow who may see whom (see DECK-014), and
it MUST keep opening.

#### Scenario: an import in February
- **GIVEN** PlayerTen's 2026 recap was last worked out on 31 January 2027
- **WHEN** their import on 3 February brings plays from December 2026
- **THEN** their 2026 recap is as it was

### Requirement: DECK-009 A deletion takes the recap with it
What a player deletes MUST leave their recap as the table says. A recap that's gone MUST NOT be counted or named in
anybody else's from the next daily run on (see DECK-005), nor be in what that run keeps to compare others with (see
DECK-021).

| What happens | Before the recap is final | Once it's final |
|---|---|---|
| the player deletes "Best scores" or "Play history" on one of the recap's mixes (see BEST-013) | it's worked out again from what is left, and goes when DECK-004 no longer names them | the whole recap goes |
| the account is purged | it goes (see PURGE-004) | it goes |

#### Scenario: a deletion after the year is closed
- **GIVEN** PlayerEleven's 2026 recap is final
- **WHEN** they delete their Phoenix 2 "Best scores" in March 2027
- **THEN** they have no 2026 recap

### Requirement: DECK-010 A second account on the same card counts in nobody else's recap
Two accounts MUST be read as one player's when ten or more of their dated plays on Phoenix 2 are the same: the same
chart, moment, score and Perfects. Where one of the two plays has no judgments, the same score MUST be enough. A
Perfect Game MUST NOT count here, because friends who play together can both have one on the same song. The one with
fewer plays MUST get a recap of its own like any other, and MUST NOT be counted, compared with or named in anybody
else's: no average, place, partner, board or count takes it in.

#### Scenario: an old account that still gets imports
- **GIVEN** PlayerTwelve's old and new account both hold the same 300 plays from one card, and the new one 200 more
- **WHEN** the recaps are worked out
- **THEN** both accounts have a recap
- **AND** the old account is nobody's partner, not even PlayerTwelve's own

#### Scenario: friends with the same Perfect Games
- **GIVEN** PlayerTwentyNine and PlayerThirty finished 80 songs in the same second, seven of them with a Perfect Game each and the rest with different scores
- **WHEN** the recaps are worked out
- **THEN** they count as two players

### Requirement: DECK-011 A place in the world comes from the official boards alone
A player's place in the world MUST be their best place on an official chart board, held by a board tag linked to their
account (see IMPMAP-005), in any finished weekly import of the time the recap covers (see SWEEP-011), on a board that
had 100 names or more that week. A row PIU Scores added itself (see SUPPL-007) and the PUMBILITY boards MUST NOT
count. Of several first places it MUST be the one the fewest players share, then the one on the board with the most
names, both as they were in the last week the player held it.

#### Scenario: two first places
- **GIVEN** PlayerThirteen shared first place on Skybound D20 with 23 others in September, and in October held it alone on Slam S18, a board of 300 names
- **WHEN** their recap is worked out
- **THEN** their place in the world is 1st, on Slam S18

#### Scenario: a row PIU Scores added
- **GIVEN** the only board with PlayerFourteen's name on it has it as a supplemented row
- **WHEN** their recap is worked out
- **THEN** they have no place in the world

### Requirement: DECK-012 How many people a player is ahead of
The people a player is ahead of on a chart MUST be the other players whose best pass on it, on the same mix, scores
below the player's. A recap MUST tell the number for the chart where it's highest.

#### Scenario: the chart that says most
- **GIVEN** PlayerFifteen's best pass beats 12 players' on Napalm D23 and 85 players' on Conflict S17
- **WHEN** their recap is worked out
- **THEN** it tells the 85, on Conflict S17

### Requirement: DECK-013 Who may open a recap
`/Player/{UserId:guid}/Recap/{Edition}` MUST show the recap its address names as the table says, whatever the mix in
view, and MUST NOT tell a private player from an address that names nobody. An address naming a recap there isn't,
such as `2031`, MUST answer as PAGE-012 says.

| Player | Visitor | Outcome |
|---|---|---|
| public | anyone, signed in or not | the recap |
| private | the player, signed in | the recap |
| private | anyone else, a rival or a community mate included | sent to `/` |
| no such account | anyone | sent to `/` |

#### Scenario: a private community mate
- **GIVEN** PlayerSixteen's profile is private, and PlayerSeventeen shares the community Example Crew with them
- **WHEN** PlayerSeventeen opens PlayerSixteen's recap
- **THEN** they are sent to `/`

#### Scenario: a public player
- **GIVEN** PlayerEighteen's profile is public
- **WHEN** a visitor who isn't signed in opens PlayerEighteen's recap
- **THEN** the recap is shown

### Requirement: DECK-014 Whose names a recap shows
A recap MUST name another player, with their picture, only to a viewer who may see them (see VISIBLE-002), asked again
each time the page is opened, once it's final too. Everybody else MUST be counted and never named, as in "and 12
more", and the page MUST NOT say why. The name and the picture MUST be the ones the player has now.

#### Scenario: a partner goes private
- **GIVEN** PlayerNineteen's recap names public PlayerTwenty, whom they share no community with and don't hold as a rival
- **WHEN** PlayerTwenty makes their profile private and PlayerNineteen opens their recap again
- **THEN** PlayerTwenty's name and picture are not in it
- **AND** nothing says that somebody is private

#### Scenario: two viewers
- **GIVEN** private PlayerTwentyOne is one of the people in PlayerTwentyTwo's recap, and PlayerTwentyThree shares Example Crew with both
- **WHEN** PlayerTwentyThree and a visitor who isn't signed in each open PlayerTwentyTwo's recap
- **THEN** PlayerTwentyThree reads PlayerTwentyOne's name
- **AND** the visitor reads one more in the number of the others

### Requirement: DECK-015 A recap talks to its player, whoever is looking
"You" MUST stay the player for every viewer, and the page MUST say whose recap it is: over the slides stand "PIU
Scores · 2026", the player's picture and their name, which lead back to the player's page. What the table lists MUST
show to the player alone, and a line that rests on it MUST be left out for anybody else.

| Only the player reads | Because |
|---|---|
| a weekday or a clock time | it says when somebody is out |
| how many of the people in it they know, as in "You know four of them." | it's about their own communities; anybody else reads the plain number |

#### Scenario: a friend looks in
- **GIVEN** a visitor opens public PlayerTwentyFour's recap
- **WHEN** they choose the name over the slides
- **THEN** they are on PlayerTwentyFour's page

#### Scenario: a set of weekdays
- **GIVEN** public PlayerTwentyFour's type slide reads "On a pad 8 of 11 Saturdays and 5 of 11 Tuesdays."
- **WHEN** a visitor opens their recap
- **THEN** the slide names the type, without that line

### Requirement: DECK-016 The page arrives whole, outside the app
A recap MUST arrive whole in its first response and MUST NOT open a live connection: with no script running, every
slide MUST be there from top to bottom, finished and still. It MUST carry no app bar and no bottom nav (see NAV-001),
MUST wear colors of its own whatever the theme (see THEME-002), MUST be titled "{name} · PIU Scores 2026", and MUST
ask search engines to leave it out of their results.

#### Scenario: a reader that runs no script
- **GIVEN** a reader that runs no script requests public PlayerTwentyFive's recap
- **WHEN** the first response arrives
- **THEN** every slide's words and numbers are in the HTML

### Requirement: DECK-017 One slide at a time, on any screen
The page MUST come to rest on one slide at a time. A swipe, the wheel, the arrow keys, the space bar, Page Up and Page
Down MUST go to the next or the one before, and Home and End to the first and the last; a slide taller than the screen
MUST be read to its end first. Folding, unfolding and turning the screen MUST keep the slide. The slides MUST fit
every screen from a phone 360 pixels wide to a big monitor, a phone on its side included, and a title too long for its
place in the page's language MUST get smaller and MUST NOT be cut.

#### Scenario: unfolding a phone
- **GIVEN** PlayerTwentySix reads the fifth slide on a folded phone
- **WHEN** they unfold it
- **THEN** the fifth slide is still the one on screen

### Requirement: DECK-018 A page behind a slide opens over it and closes three ways
What a slide leads to MUST open over the deck and cover it, and MUST close with its X, Escape and the browser's back
button, each leaving the viewer on the slide they came from. Its pictures MUST NOT be loaded before it's opened.

#### Scenario: the back button
- **GIVEN** PlayerTwentySeven has opened the page behind their kind of year
- **WHEN** they press their phone's back button
- **THEN** that page closes and the slide is there
- **AND** they haven't left the recap

### Requirement: DECK-019 With less motion everything stands still and complete
A slide MUST arrive with movement once, the first time it's on screen, and MUST then stand still. For a viewer whose
device asks for less motion nothing MUST move: every slide and every page behind one MUST stand complete at once.

#### Scenario: less motion
- **GIVEN** a visitor's device asks for less motion
- **WHEN** they go to a slide they haven't seen
- **THEN** it stands there complete, and nothing moves

### Requirement: DECK-020 The last slide says how fresh the numbers are
The last slide MUST say, in small print, when the recap was last worked out: "Updated {day}", and once it's final
"Final. Worked out {day}.".

#### Scenario: the middle of January
- **GIVEN** PlayerTwentyEight's 2026 recap was last worked out on 14 January 2027
- **WHEN** they reach the last slide
- **THEN** it reads "Updated January 14"

### Requirement: DECK-021 A player's own recap follows their scores within a minute
When a player's plays or scores have changed, their own recap MUST be worked out again, theirs alone, once their
ratings and titles are saved (see HILITE-001), and MUST show within a minute of that: after an import, a first one and
one that raised no record (see BATCH-008) included, after typed scores are announced (see BATCH-003), and after an
undo or a deletion. What it says about everybody else MUST be as the last daily run found it (see DECK-005), also when
the site has started since that run. Only after a release that changes what a run keeps for this, or a recap's rules,
MUST everybody be worked out first: the first such player MUST set that run off, unless one is under way or was tried
less than an hour ago. An account with far more plays than any player makes MUST be left to the daily run. Working the
same scores out twice MUST give the same recap.

#### Scenario: a first import
- **GIVEN** PlayerTwentyNine has never imported, and the daily run has been
- **WHEN** their first Phoenix 2 import has ended and their ratings and titles are saved
- **THEN** within a minute they have a recap
- **AND** it compares them with everybody as of that morning

#### Scenario: right after a deploy
- **GIVEN** the daily run has been, and the site has started again since with a release that changed nothing about recaps
- **WHEN** PlayerThirtyOne's import has ended and its ratings and titles are saved
- **THEN** within a minute their recap holds it, compared with everybody as that run found them

#### Scenario: an import that raised nothing
- **GIVEN** PlayerThirty's import brings nine new fails on Vector D24 and no record
- **WHEN** a minute has passed
- **THEN** their recap counts the nine fails

### Requirement: DECK-022 `/Recap/{Edition}` leads to your own
`/Recap/{Edition}` MUST send a signed-in player to their own recap of that name, and a visitor who isn't signed in to
`/Login`, coming back to `/Recap/{Edition}` once they have signed in (see SIGNIN-008).

#### Scenario: a link for everybody
- **GIVEN** a visitor who isn't signed in opens `/Recap/2026`
- **WHEN** they sign in as PlayerThirtyOne
- **THEN** PlayerThirtyOne's 2026 recap opens

### Requirement: DECK-023 Where a recap is linked from
The newest recap MUST be linked from the places in the table, on every mix, and from the dialog of DECK-024, whether
or not the player it belongs to has one; whoever opens it for a player without one reads what Y26OTHER-013 to
Y26OTHER-015 and Y26OTHER-018 say.

| Where | The link | Offered |
|---|---|---|
| the menu | "My Recap" | to every signed-in player (see NAV-022) |
| a player's page | "2026 Recap →", beside Sessions | for a public player, or your own page (see PLAYER-014) |
| a community's leaderboard (see CBOARD-005) | "2026 Recap" in a member's opened row (see CBOARD-017) | when the member is public |

#### Scenario: a community's leaderboard on Rise
- **GIVEN** PlayerThirtyTwo is a public member of Example Crew and PlayerThirtyThree a private one
- **WHEN** a visitor whose mix in view is Rise opens Example Crew's leaderboard
- **THEN** PlayerThirtyTwo's row carries the "2026 Recap" button and PlayerThirtyThree's does not

### Requirement: DECK-024 A player is told once that their recap is there
A signed-in player who has the newest recap MUST be shown, once, on the first page with the app bar they open after it
exists, a dialog reading "Your 2026 is ready" and "A year of Pump, on every mix, in one recap. Go see yours, and
screenshot the good parts.", with Open, which goes to their recap, and Close. It MUST be remembered for the account
(see ACCOUNT-014) the moment it is shown, for that recap alone: having seen an older recap's dialog MUST NOT keep this
one away. A player without a recap MUST NOT be shown it, and nothing is remembered for them.

#### Scenario: somebody who saw the last one's
- **GIVEN** PlayerThirtyFour was shown an older recap's dialog, has a 2026 recap and hasn't been shown its dialog
- **WHEN** they open `/Charts`
- **THEN** the dialog reads "Your 2026 is ready"
- **AND** it isn't shown on the page they open after that

### Requirement: DECK-025 The card can be shared
The card MUST carry a "Share" button. On a device with a share sheet of its own it MUST open that sheet with the
picture of the card (see DECK-026), the title "{name}'s 2026" and the recap's address; a picture that is seconds late
is left out. Anywhere else, and when the sheet can't be opened, it MUST copy the address and say "Link copied". A
private player's MUST hand over the picture and the title without the address, which leads nobody else to it, and on a
device without a share sheet their card MUST carry no such button.

#### Scenario: on a computer
- **GIVEN** public PlayerThirtyFive reads their recap on a computer with no share sheet
- **WHEN** they press "Share"
- **THEN** the recap's address is on their clipboard
- **AND** the button says "Link copied"

#### Scenario: a private player
- **GIVEN** PlayerThirtyFive has made their profile private since, and reads their recap on a phone
- **WHEN** they press "Share"
- **THEN** the phone's share sheet opens with the picture of the card, and without an address

### Requirement: DECK-026 A shared link shows the card as a stranger would see it
A public player's recap MUST carry preview tags in its first response, with a picture of their card as the preview
image: 1200 by 630 pixels, drawn on the server from the recap as it stands, in the page's language, holding only what
a visitor who isn't signed in may see (see DECK-014, DECK-015). It MUST show the player's name and picture, what the
card leads with and up to two lines that back it up, with every letter drawn, marks included, of Europe's Latin,
Cyrillic and Greek alphabets, of Vietnamese, of Korean and of Japanese; only a sign that is none of these, such as an
emoji, is left out. A private player's link MUST carry nothing of theirs (see DECK-013), and one of a player with no
recap no preview tags. The address of a private player's picture MUST answer as not found to everybody but the player
themself, signed in, also when it worked before, and where there is no recap to everybody. How often one visitor may
ask for a picture has a limit.

#### Scenario: a link in a chat
- **GIVEN** public PlayerThirtySix's card leads with Cool Head
- **WHEN** their recap's address is pasted into a chat that shows previews
- **THEN** the preview is the picture of their card, with their name and Cool Head

#### Scenario: a letter few fonts have
- **GIVEN** public PlayerThirtySeven calls themself Łukasz
- **WHEN** their recap's address is pasted into a chat that shows previews
- **THEN** the picture reads Łukasz, not ukasz

#### Scenario: gone private since
- **GIVEN** PlayerThirtySix makes their profile private after somebody saved the picture's address
- **WHEN** that address is opened
- **THEN** it is not found
