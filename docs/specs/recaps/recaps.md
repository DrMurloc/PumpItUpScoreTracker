---
prefix: DECK
claims:
  routes: ["/Player/{UserId:guid}/Recap/{Edition}", "/Recap/{Edition}"]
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
player's record on it (see BEST-001), is a pass. A record made after the time the recap covers MUST NOT count, a new
player's aside (see Y26OTHER-002), except on Phoenix: there one without a date MUST count, and in place of one with a
date the score the chart had before that time, when it had one. A pass under 100,000 MUST be left out of everything as
a typing mistake, and a fail that low MUST count. Plays MUST be read back to the first day the recap covers, so a
number here can be higher than the same number on the player's page, which starts later (see NUMBERS-001).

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
A session MUST be a player's dated plays on one mix, in the order they were played, until more than eight hours pass
between one and the next; in the year's numbers (see Y26-025) it's their plays on all of them. A play without a date
MUST belong to no session. A recap goes by when a play was made, so its sessions can differ from the Sessions page's,
which go by when scores arrived (see UNDO-004). A day MUST be the player's own (see Y26BADGE-009), and a month the one
that day is in, except where a rule says otherwise. What the site did MUST have the date in UTC: when it first saw a
player, rated them or ran an import for them, and when it worked out a recap.

#### Scenario: a long night
- **GIVEN** PlayerFour's dated plays are at 19:00 and 23:30 UTC on 2026-10-03, at 06:45 UTC the next morning, and at 15:00 UTC that afternoon
- **WHEN** their recap is worked out
- **THEN** the first three are one session
- **AND** the fourth starts another, because more than eight hours passed
- **AND** the first three are on one day of theirs, 3 October, and the fourth is on the next

### Requirement: DECK-004 Who has a recap
A recap MUST be worked out for every player who has passed a chart on any mix and has a score on one of the recap's
mixes from the time it covers: a dated play made in it, or a score without a date that was saved in it. No other
player SHALL have one, and each player MUST have at most one of each recap, which every working-out replaces whole. An
account with more than 20,000 plays on record MUST have none and MUST count in nobody else's, and whoever opens their
own there MUST find the page of Y26OTHER-013.

#### Scenario: not one pass
- **GIVEN** PlayerFive has twelve plays on Phoenix 2 this year, every one a fail, and has never passed a chart on any mix
- **WHEN** the 2026 recaps are worked out
- **THEN** PlayerFive has none

#### Scenario: only an older mix
- **GIVEN** PlayerSix uploaded their old XX scores in March 2026 and holds nothing else
- **WHEN** the 2026 recaps are worked out
- **THEN** PlayerSix has none

#### Scenario: more plays than anybody makes
- **GIVEN** PlayerSeven's account holds 20,001 plays
- **WHEN** their next import has ended
- **THEN** they have no recap
- **AND** nobody who is worked out after that is compared with them

### Requirement: DECK-007 A recap that can't be worked out keeps the one before
A player's recap that can't be worked out MUST stay as it was, and MUST NOT stop anybody else's, nor the import, the
announcement or anything else that set it off.

#### Scenario: one that fails while the site fills the recaps
- **GIVEN** a release on Tuesday has everybody worked out again (see DECK-027), and PlayerNine's recap from Monday fails
- **WHEN** everybody else has been worked out
- **THEN** PlayerNine's recap reads as it did on Monday
- **AND** everybody else's is Tuesday's

### Requirement: DECK-008 A final recap never changes again
From the moment DECK-001 gives, everybody MUST be worked out one last time, a few players at a time as DECK-027 says,
also when a restart comes in between, and what was kept to compare others with (see DECK-028) MUST then be deleted.
After that a recap MUST NOT be worked out again and MUST NOT be made for a player who has none, whatever would set it
off: an import, a typed score, an undo, an opening or a start of the site. Only a deletion MUST reach a final recap
(see DECK-009). Whose names it shows MUST still follow who may see whom (see DECK-014), and it MUST keep opening.

#### Scenario: an import in February
- **GIVEN** the 2026 recap is final, and everybody was worked out one last time on 1 February 2027
- **WHEN** PlayerTen's import on 3 February brings plays from December 2026
- **THEN** their 2026 recap is as it was

#### Scenario: a restart on the last day
- **GIVEN** 700 of 1,170 players have been worked out for the last time
- **WHEN** the site restarts at 12:40 UTC on 1 February 2027
- **THEN** the other 470 are worked out too, and nobody after them

### Requirement: DECK-009 A deletion takes the recap with it
What a player deletes MUST leave their recap as the table says. A recap that's gone MUST take what was kept of its
player with it (see DECK-028): nobody worked out after that is compared with them, and no recap worked out after that
counts or names them.

| What happens | Before the recap is final | Once it's final |
|---|---|---|
| the player deletes "Best scores" or "Play history" on one of the recap's mixes (see BEST-013) | it's worked out again from what is left, and goes when DECK-004 no longer names them | the whole recap goes |
| the account is purged | it goes (see PURGE-004) | it goes |

#### Scenario: a deletion after the year is closed
- **GIVEN** PlayerEleven's 2026 recap is final
- **WHEN** they delete their Phoenix 2 "Best scores" in March 2027
- **THEN** they have no 2026 recap

### Requirement: DECK-010 A second account on the same card counts in nobody else's recap
Two accounts MUST be read as one player's when ten or more of their dated plays on Phoenix 2 from official imports are
the same: the same chart, moment, score and Perfects. Where one of the two plays has no judgments, the same score MUST
be enough. A Perfect Game MUST NOT count here, because friends who play together can both have one on the same song.
The one with fewer plays MUST get a recap of its own like any other, and MUST NOT be counted, compared with or named
in anybody else's: no average, place, partner, board or count takes it in.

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
names, both as they were in the last week the player held it, and then the first by its chart's name.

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
below the player's. A recap MUST tell the number for the chart where it's highest, the first by name of several alike.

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
A recap MUST name another player, with their picture, only to a viewer who may see them (see VISIBLE-002) and who may
know why they're in it (see Y26FLAG-005), asked again each time the page is opened or the rest of a list is asked for
(see DECK-030), once it's final too. Everybody else MUST be counted and never named, as in "12 private", but for the
rest of a shared first place, whom the official board names itself (see Y26-020). The name and the picture MUST be the
ones the player has now.

#### Scenario: a partner goes private
- **GIVEN** PlayerNineteen's recap names public PlayerTwenty, whom they share no community with and don't hold as a rival
- **WHEN** PlayerTwenty makes their profile private and PlayerNineteen opens their recap again
- **THEN** PlayerTwenty's name and picture are not in it
- **AND** where a list would name them they are one more in the number of the private ones

#### Scenario: two viewers
- **GIVEN** private PlayerTwentyOne is one of the people in PlayerTwentyTwo's recap, and PlayerTwentyThree shares Example Crew with both
- **WHEN** PlayerTwentyThree and a visitor who isn't signed in each open PlayerTwentyTwo's recap
- **THEN** PlayerTwentyThree reads PlayerTwentyOne's name
- **AND** the visitor reads one more in the number of the private ones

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
A recap MUST arrive whole in its first response, but for the rest of a long list (see DECK-030), and MUST NOT open a
live connection: with no script running, every slide MUST be there from top to bottom, finished and still. It MUST
carry no app bar and no bottom nav (see NAV-001), MUST wear colors of its own whatever the theme (see THEME-002), MUST
be titled "{name} · PIU Scores 2026", and MUST ask search engines to leave it out of their results.

#### Scenario: a reader that runs no script
- **GIVEN** a reader that runs no script requests public PlayerTwentyFive's recap
- **WHEN** the first response arrives
- **THEN** every slide's words and numbers are in the HTML

### Requirement: DECK-017 One slide at a time, on any screen
The page MUST come to rest on one slide at a time. A swipe, the wheel, the arrow keys, the space bar, Page Up and Page
Down MUST go to the next or the one before, and Home and End to the first and the last; a slide taller than the screen
MUST be read to its end first. While the keyboard is on a choice a slide offers, such as the boards the flag's
sentence names (see Y26FLAG-001), the arrow keys and the space bar MUST choose there instead. Folding, unfolding and
turning the screen MUST keep the slide. A scroll, on a slide or on a page behind one, MUST NOT make a phone's browser
put its address bar away: everything here is as large as the window, and would change its size under the finger. The
slides MUST fit every screen from a phone 360 pixels wide to a big monitor, a phone on its side included, and a title
too long for its place in the page's language MUST get smaller and MUST NOT be cut.

#### Scenario: unfolding a phone
- **GIVEN** PlayerTwentySix reads the fifth slide on a folded phone
- **WHEN** they unfold it
- **THEN** the fifth slide is still the one on screen

#### Scenario: a flick in Chrome on a phone
- **GIVEN** PlayerTwentySix reads the second slide in Chrome on their phone, with its address bar in sight
- **WHEN** they flick to the next one
- **THEN** the third slide comes to rest
- **AND** the address bar is still there, and nothing on the slides has changed its size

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
undo or a deletion. While DECK-028 has every recap stand still, theirs MUST follow as soon as that is over. Working
the same scores out twice MUST give the same recap.

#### Scenario: a first import
- **GIVEN** PlayerTwentyNine has never imported
- **WHEN** their first Phoenix 2 import has ended and their ratings and titles are saved
- **THEN** within a minute they have a recap
- **AND** nobody else's scores were read for it

#### Scenario: right after a deploy
- **GIVEN** the site has just started again with a release that changed nothing about recaps
- **WHEN** PlayerThirtyOne's import has ended and its ratings and titles are saved
- **THEN** within a minute their recap holds it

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

### Requirement: DECK-027 The site fills the recaps by itself, a few players at a time
Where recurring jobs are not parked (`PreventRecurringJobs`), every start of the site MUST look for the players whose
recap is behind and work them out, a few at a time, each few saved before the next are read, until nobody is left.
Behind MUST be whoever DECK-004 names and who hasn't been worked out yet; whoever has scores that were saved after
they were worked out; whoever has undone an import (see UNDO-010) or deleted scores or plays (see DECK-009) since
then, which MUST be written down the moment they do; whoever DECK-004 no longer names, who MUST lose their recap; and,
after a release that changes a recap's rules or its slides, everybody, with every type and kind of year chosen anew
when the rules changed (see Y26TYPE-008, Y26TYPE-018). A restart MUST cost no more than the few at hand. A score on a
legacy mix has no stored session (see UNDO-003), so it isn't found this way: it MUST come in with the player's next
import or opening. Whoever imports or opens their own recap meanwhile (see DECK-021, DECK-029) MUST NOT wait for more
than those few. It MUST read scores and official boards a little at a time and rest after each piece as long as the
piece took, so that other work gets through, and nothing MUST work everybody out on a schedule.

#### Scenario: a new slide
- **GIVEN** 1,170 players have a 2026 recap, and a release brings a new slide
- **WHEN** the site has started with it
- **THEN** all of them get the slide within the next hours, and nobody had to set anything off
- **AND** each recap stays as it was until its own is saved

#### Scenario: a restart in the middle
- **GIVEN** 600 of the 1,170 have been worked out since that release
- **WHEN** the site restarts
- **THEN** it goes on with the 570 who are left

#### Scenario: an import the site forgot
- **GIVEN** PlayerSeven's import was saved at 11:46, and the site restarted before their recap had followed
- **WHEN** the site has started again
- **THEN** it finds PlayerSeven by the time of that import and works them out, and nobody who is up to date

#### Scenario: an undo and a deletion the site forgot
- **GIVEN** PlayerEight undid an import at 20:10 and PlayerNine deleted their "Play history" on Phoenix 2 at 20:11, and the site restarted before their recaps had followed
- **WHEN** the site has started again
- **THEN** it works both out from what is left, and nobody who is up to date

### Requirement: DECK-028 Everybody is compared with what was kept of the others
Whenever a player is worked out, what the others get compared with MUST be kept beside their recap, in place of what
was kept before, and what a recap says about other players MUST come from that alone: no score of theirs is read for
it. After a release that changes what is kept, no recap MUST be worked out until nearly every player with scores on
the recap's mixes has it, all but one in fifty at most, so that nobody is compared with half of the players: until
then every recap MUST stay as it was. A recap that was worked out while the others were still of before a release MUST
be worked out once more when nearly all of them have followed it. Where what is kept of somebody can't be compared
with, it MUST be left out until that player is worked out again, and MUST NOT stop anybody else's recap. When that
would leave out more than one in fifty, or when the site has only run short of memory, what is kept of everybody MUST
stay as it is, and every recap with it: after a lack of memory the site goes on filling five minutes later.

#### Scenario: somebody else improves
- **GIVEN** PlayerEight's recap says they're ahead of 12 people on Napalm D23, one of them PlayerNine
- **WHEN** PlayerNine's import has brought a better score there than PlayerEight's, and PlayerEight's next import has ended
- **THEN** PlayerEight's recap says 11

#### Scenario: half of the players
- **GIVEN** a release changed what is kept, and 900 of 1,914 players with scores have been through since
- **WHEN** PlayerTen opens their recap
- **THEN** it reads as it did before the release

#### Scenario: one account nobody can be compared with
- **GIVEN** what is kept of PlayerTwelve can't be compared with anybody's
- **WHEN** PlayerThirteen's import has ended
- **THEN** PlayerThirteen's recap holds it, compared with everybody but PlayerTwelve
- **AND** the log names PlayerTwelve's account

### Requirement: DECK-029 Opening your own recap when it's more than a day old brings it up to date
Whoever opens a recap MUST see it at once, as it is. When it's the player themself, it isn't final, and it was worked
out more than a day ago, or before a release that everybody is worked out again for (see DECK-027), it MUST be worked
out again right after that, ahead of whoever is left, so that it takes in what has no event of its own: a world board,
a title, a community, a corrected level, or somebody else who does more of something by now. When anybody else opens
it, signed in or not, nothing MUST be worked out for it.

#### Scenario: a corrected level
- **GIVEN** PlayerEleven's recap was worked out on Monday, and on Tuesday the level of a chart they passed was corrected from 21 to 22
- **WHEN** PlayerEleven opens it on Wednesday
- **THEN** it's there at once, with the pass at level 21
- **AND** whoever opens it a minute later reads it at level 22

### Requirement: DECK-030 A list that stops opens the rest
Where a list in a recap says how many more there are, choosing that MUST show them right there, and the page MUST stay
where it was. In a list of people they MUST be everybody else on it whom the viewer may see (see DECK-014), whether the
player knows them or not, by name and after the ones the player knows, and then the number of those who can't be named.
Whoever is named there MUST open like anybody else a recap names, also after the page was reloaded in between, but for
the names an official board gives (see Y26-020). The rest MUST NOT come with the page, only once somebody asks for it.
A list that holds the best or the first few of something MUST NOT say how many more there are.

#### Scenario: everybody else with an achievement
- **GIVEN** 152 players have Taco Cat, PlayerThirtyEight and twelve people they know among them, and they may see 105 of the other 139
- **WHEN** they open its page and choose "and 139 more"
- **THEN** the 105 stand under the twelve by name
- **AND** "34 private" comes last

#### Scenario: somebody from the rest
- **GIVEN** PlayerThirtyNine has chosen public PlayerForty among those 105, and reloads the page
- **WHEN** it's there again
- **THEN** PlayerForty's page is open
