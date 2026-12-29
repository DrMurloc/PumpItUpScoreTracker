---
prefix: TDRAW
claims:
  routes: [/Tournament/{TournamentId:guid}, /Tournament/{TournamentId:guid}/Match/{Slug:guid}]
  discord: [tournament draw card]
---
# Tournament draws - a tournament's matches on one page, for its staff and everybody who follows

## Purpose

A tournament draws its charts on one page, and everybody opens the same one. Every match that is on is a card with its
charts in small, and a press makes it large, so a player waiting their turn, or a friend at home, sees what is drawn,
protected and vetoed as it happens. The staff - the Head TO, the TOs and the Assistants - and the maintainer find
their buttons on it: they set up what each round draws, draw a match from one of these presets, hand a phone to
whoever protects and vetoes, and put the match away once it is played, from as many devices as they like at once. The
page manages draws, not players: it keeps no list of them, no results, and nothing that leads from one match to
another. Making a tournament (see TOURN-002), its staff and their invite links (see TOURN-001, TOURN-005) and its
Discord channel (see TOURN-007) belong to the tournaments spec. How a draw deals its cards (see DRAWPLAN-001), the
page a draw is made on (see RAND-020), match mode (see RAND-030) and the link to somebody's own draw (see
SPECTATE-001) have specs of their own. Discord's behavior is not described here.

## Requirements

### Requirement: TDRAW-017 A tournament has one page, the same for everybody
`/Tournament/{the tournament's id}` MUST open the tournament's page for anyone who has the address, signed in or not,
and MUST show everybody what the table says; the buttons TDRAW-002 gives the staff, and the presets where TDRAW-030
puts them, MUST be the only difference. `/ChartRandomizer?tournament=` with a tournament's id MUST lead there, and an
id no tournament has MUST be answered with the 404 page (see PAGE-012).

| Part of the page | What it holds |
|---|---|
| its head | the tournament's name, "LIVE" beside it while a match is active (see TDRAW-018), and Share (see TDRAW-028) |
| the active matches | a card for each (see TDRAW-019); with none, "No active matches", or "No matches yet" before the first one |
| "Done", with how many | the matches that are done (see TDRAW-022), folded away while a match is active |
| "What each round draws", for everybody who is not offered Presets (see TDRAW-006) | folded away: the presets that have a draw, each with what it draws (see PRESET-003) |

#### Scenario: a player waiting their turn
- **GIVEN** Bumble Bee Brawl has two active matches, and PlayerSix, who holds no role on it, was given its address
- **WHEN** they open it on their phone without signing in
- **THEN** both matches are on the page as cards, and "LIVE" stands beside "Bumble Bee Brawl"
- **AND** no New match button is offered

### Requirement: TDRAW-002 What each role may do
Each action in the table MUST be offered on a tournament's page only to the people it marks, and MUST be refused from
anyone else, however it is asked for (see TDRAW-016); the maintainer MUST be able to do everything a Head TO can.
Staff, invite links and the tournament's Discord channel are the tournaments spec's (see TOURN-001).

| Action | Head TO | TO | Assistant | Anyone else |
|---|---|---|---|---|
| Look at every match, active or done, and share it | yes | yes | yes | yes |
| New match, and taking it back with Undo (see TDRAW-004) | yes | yes | yes | no |
| Protect and veto, End match, Restore, Edit this match, Change the draw | yes | yes | yes | no |
| Push to Discord | yes | yes | yes | no |
| Delete a match | yes | yes | no | no |
| Add, change, rename or delete a preset, and save a match's draw as one | yes | yes | no | no |

#### Scenario: an Assistant corrects a name
- **GIVEN** PlayerTwo is an Assistant on Bumble Bee Brawl, and "Pools #2" is large on their page
- **WHEN** they open Edit this match
- **THEN** they can change its name and who is playing
- **AND** it offers no Delete match

#### Scenario: an Assistant and the presets
- **GIVEN** PlayerTwo is an Assistant on Bumble Bee Brawl, whose preset "Pools" draws 5 cards
- **WHEN** they open its page
- **THEN** it offers New match, and no Presets
- **AND** "What each round draws" shows what "Pools" draws

### Requirement: TDRAW-018 A match is active until it is ended, or until a day passes without a change
A match MUST be active from its draw until staff end it (see TDRAW-022) or until 24 hours have passed since its last
change, whichever comes first, and MUST be done from then on. Nothing else ends one. The table says what a change is.

| What happens to the match | Is it a change? |
|---|---|
| its cards are drawn, swapped, added, taken out or put in another order | yes |
| a chart is protected, vetoed, cleared or restored, or a mark is taken back | yes |
| it is brought back from Done with Restore | yes |
| End match is taken back with Undo (see TDRAW-022) | no |
| its name or who is playing is edited, or it is shared or pushed to Discord | no |

#### Scenario: pools drawn the evening before
- **GIVEN** "Pools #3" was drawn on Friday at 22:00, and nothing in it has changed since
- **WHEN** PlayerTwo opens the page on Saturday at 09:00
- **THEN** "Pools #3" is among the active matches

#### Scenario: a match nobody ended
- **GIVEN** "Pools #3" last changed on Friday at 22:00
- **WHEN** PlayerTwo opens the page on Saturday at 23:00
- **THEN** "Pools #3" is under "Done", as ended an hour ago

### Requirement: TDRAW-019 What a match's card shows
An active match's card MUST show its name, who is playing under it, never cut short, and its charts in the order of
play, each with its jacket, its level on the match's mix, its mark (see GAMELIB-033), and its song's name where there
is room to read it. At the right of the name it MUST say what the table says, and for three minutes after a change it
MUST stand out from the other cards. The cards MUST stand in as many columns as fit; with five or more, the first
three MUST keep their charts in one column and the first four in two, and the others show none. A chart the match's
mix does not hold any more MUST be left out.

| The last change | The card says |
|---|---|
| a chart was protected or vetoed in the last three minutes, on a page that was open then | the mark and the song, in words: "Vetoed Chimera" |
| any other | how long ago it was: "just now", "6 min ago", "2 h ago" |

#### Scenario: a veto on the next machine
- **GIVEN** PlayerSix has the page open, and "Quarterfinals #1" holds Chimera D22
- **WHEN** an Assistant vetoes Chimera
- **THEN** Chimera is grey with a cross in its place on the card, which says "Vetoed Chimera"
- **AND** four minutes later the card says "4 min ago"

### Requirement: TDRAW-020 The newest draw stands first, and quiet matches at the end
The cards MUST stand in the order the matches were first drawn, the newest first, and a match in which nothing has
changed for an hour MUST stand behind all the others. A mark, cards that are drawn again and a new name MUST NOT move
a card.

#### Scenario: a veto moves nothing
- **GIVEN** "Quarterfinals #1" was drawn ten minutes ago and "Quarterfinals #2" two minutes ago
- **WHEN** a chart is vetoed in "Quarterfinals #1"
- **THEN** "Quarterfinals #2" still stands first

### Requirement: TDRAW-021 A press makes a match large, at an address of its own
A press on a match MUST make it large at the top of the page, its charts as large as fit, with the other active
matches under it as small cards without charts; a press on one of those MUST switch to it, and a press on the large
one's name or its arrow, or Escape, MUST show all of them again, where the reader was before. The large match MUST
have an address of its own, `/Tournament/{the tournament's id}/Match/{the match's link id}`, which no change to the
match changes: Back in the browser MUST go back one step, a reload MUST stay on the match, and the address of a match
that is gone MUST open the tournament's page. Staff MUST find what they can do with a match on the large one alone:
below 960 pixels wide in the bar above the bottom nav (see NAV-016), under the match's name, where New match stands
while no match is large, but on a phone held on its side on the match itself, with New match at the top. A press on
one of its charts MUST open the chart's details (see DETAILS-001). Where the match's mix is not the one in view, the
mix's name MUST stand behind who is playing.

| Charts that were vetoed and cleared (see RAND-031) | Where they are |
|---|---|
| on a match's small card, and on a done match that is large | in their places, as vetoed |
| on an active match that is large | away from the others, named under them after "Vetoed" |

#### Scenario: following one match, then another
- **GIVEN** PlayerSix opened Bumble Bee Brawl's page and made "Quarterfinals #1" large
- **WHEN** they press "Teams #1" under it, and then Back in their browser
- **THEN** all the matches are on the page again

#### Scenario: a link to a match that was deleted
- **GIVEN** PlayerSix was sent the address of "Quarterfinals #2", and a TO has deleted that match
- **WHEN** they open it
- **THEN** Bumble Bee Brawl's page opens, with its other matches

### Requirement: TDRAW-004 New match draws from a preset, on the preset's mix
New match MUST offer a line for who is playing, which can stay empty (see TDRAW-023), and under "Draw from" the
tournament's presets, each with what it draws (see PRESET-003) and the number the match will get, the one that was
drawn from last at the top, and "Set it up on the page" at the end. A press on a preset MUST make the match at once:
its cards dealt from the preset, on the mix the preset was set on, whatever mix the person who presses it has in view.
The page MUST then show the match large and say "{0} is ready" with its name and an Undo that takes the match away
again: always for a Head TO, a TO and the maintainer, and for an Assistant within a minute of the draw and while
nothing in the match has changed; after that an Assistant gets the message alone.

| Case | What happens |
|---|---|
| the preset has fewer charts than cards | the match holds the ones that fit, and the message says so instead: "Only 2 charts fit." |
| no chart fits the preset | its row says "Nothing to draw" and cannot be pressed |
| the preset asks about scores, such as "Not passed" | the scores of the person who presses it count |
| "Set it up on the page" is pressed | a draw opens with its cards face down, on the mix in view, and becomes a match with its first cards |
| a preset still waits for its draw | a Head TO, a TO and the maintainer find it behind the others, with "Set the draw", which opens it and comes back to New match; an Assistant does not see it |
| the window is closed before anything is pressed | who is playing is still there the next time it opens |
| New match is pressed twice in a hurry | its window opens, and no match is made (see RAND-029) |

#### Scenario: the first match of the night
- **GIVEN** the preset "Pools" was set on Phoenix 2, and PlayerTwo, an Assistant, has Phoenix in view
- **WHEN** PlayerTwo opens New match, types "Pool A" and presses "Pools"
- **THEN** "Pools #1", with "Pool A" under it, is large on the page and holds Phoenix 2 charts
- **AND** the page says "Pools #1 is ready"

#### Scenario: a preset nothing fits
- **GIVEN** Bumble Bee Brawl's preset "Finals" asks for a level and a song type that no chart has together
- **WHEN** a TO opens New match
- **THEN** the row "Finals" says "Nothing to draw", and pressing it makes no match

### Requirement: TDRAW-023 A match names itself, and who is playing is one line of free text
A new match MUST be named for its preset and a number, "Quarterfinals #3": one more than the highest number that a
match of the tournament has behind that name, done ones included. One that was set up on the page MUST be named
"Match #1", and so on. Who is playing MUST be one line that can stay empty and takes anything, such as "PlayerThree vs
PlayerFour", "Pool C" or "Team Red vs Team Blue", and PIU Scores MUST NOT read anything out of it. The name can be
typed with up to 100 characters and the line with up to 250, and both MUST read as they were typed in every language.

#### Scenario: two machines at once
- **GIVEN** Bumble Bee Brawl's newest match from the preset "Pools" is "Pools #3"
- **WHEN** two Assistants each press "Pools" in New match at the same moment
- **THEN** one match is named "Pools #4" and the other "Pools #5"

### Requirement: TDRAW-008 Editing a match's name and who is playing
Edit this match MUST hold the match's name and who is playing, and Save MUST save both for everybody, with the spaces
around them dropped. A blank name MUST be refused with "Give it a name.". An edit MUST keep the match's address and
its place on the page, and MUST NOT count as a change (see TDRAW-018).

#### Scenario: naming the final
- **GIVEN** a match named "Finals #1"
- **WHEN** its Head TO saves "  Grand Final  " as its name
- **THEN** the match is named "Grand Final" on every open page
- **AND** its address is unchanged

### Requirement: TDRAW-025 Protect and veto opens the match in match mode
Protect and veto on an active match MUST open it in match mode (see RAND-030), headed by its name and who is playing,
so a phone can be handed to the players. The one way out MUST carry the tournament's name and MUST lead to the
tournament's page with the match large. A new match MUST open large and not in match mode: some are only played.

#### Scenario: the phone comes back
- **GIVEN** two players vetoed two charts of "Quarterfinals #1" on PlayerTwo's phone, in match mode
- **WHEN** PlayerTwo presses "Bumble Bee Brawl"
- **THEN** the tournament's page shows "Quarterfinals #1" large, with both vetoes

### Requirement: TDRAW-024 Change the draw opens an active match's own draw
Change the draw MUST open the match as a draw on the Chart Randomizer (see RAND-020), under its name with "LIVE"
beside it, with its cards and the buckets they came from, and MUST lead back to the tournament's page with the match
large. It MUST stay on the match's own mix, whatever mix is in view. What changes the match's cards there MUST be
everybody's at once, and a bucket that was changed and not drawn yet nobody's. A card that stays MUST keep its mark,
and a new one MUST have none. Whoever leaves with every dealt card replaced MUST be told "{0} is ready", with an Undo
that brings back the cards and the marks from before. A match whose cards came without buckets MUST open with one for
every 30 of them: that many cards, from the levels they are on.

#### Scenario: a redraw by mistake
- **GIVEN** "Quarterfinals #1" holds five dealt cards, one of them protected
- **WHEN** a TO draws all five again under Change the draw, goes back to the tournament's page and presses Undo
- **THEN** "Quarterfinals #1" holds the first five cards, and the same one is protected

#### Scenario: a phone on another mix
- **GIVEN** "Quarterfinals #1" was drawn on Phoenix 2, and PlayerTwo, an Assistant, has Phoenix in view
- **WHEN** they press Draw under Change the draw
- **THEN** the new cards are Phoenix 2 charts

### Requirement: TDRAW-022 End match puts a match under Done, and Restore brings it back
End match MUST end an active match at once, show all the matches again and say "{0} is done" with an Undo that makes
it active again; pressed twice in a hurry it MUST do no more than that (see RAND-029). A done match MUST be a line
under "Done" with its name, who is playing and how long ago it ended, the last one first, and a press MUST open it
large with all of its cards and their marks. It MUST offer Restore in place of Protect and veto, End match and Change
the draw, and Restore MUST make it active again as it was.

#### Scenario: ended too early
- **GIVEN** "Teams #1", with one chart protected and two vetoed, was ended an hour ago
- **WHEN** an Assistant opens it under "Done" and presses Restore
- **THEN** "Teams #1" is active again, with the same marks

### Requirement: TDRAW-010 Deleting a match asks first, and can be undone
Delete match, in Edit this match, MUST ask "Delete {0}?" with the match's name before it acts, and MUST then delete
the match with its cards for everybody, show all the matches and say "{0} is deleted" with an Undo. Undo MUST bring
the match back as it was, with its cards, marks, address and place.

#### Scenario: the wrong one
- **GIVEN** "Pools #2" holds five cards, one of them vetoed, and PlayerSix was sent its address
- **WHEN** a TO deletes it and presses Undo
- **THEN** "Pools #2" is on the page again, with the same card vetoed
- **AND** PlayerSix's link opens it

### Requirement: TDRAW-011 A match's cards are the tournament's, not a device's
Every change staff make to a match's cards or their marks MUST be saved with the match at once, so the match reads the
same on every device that opens it. Only the steps back MUST stay with the page that made them, for as long as it is
open: for each match, those of its draw and those of match mode.

#### Scenario: a second device opens the match
- **GIVEN** a TO vetoed Gargoyle in "Quarterfinals #1" on their phone
- **WHEN** another TO opens "Quarterfinals #1" on a laptop
- **THEN** Gargoyle is vetoed there

### Requirement: TDRAW-012 Every open page follows the matches
Every change to any of a tournament's matches MUST show by itself on every open page of that tournament, the staff's
and everybody else's, as the table says. A window that is open MUST stay open, with what is typed in it (see LIB-018),
unless its match is gone.

| What somebody does on another device | What this page does |
|---|---|
| draws a match, or restores one | shows its card, in its place |
| marks or clears charts, or changes the match's cards, its name or who is playing | shows it wherever the match is on this page: its card, the large one, match mode and its draw |
| ends a match | puts it under "Done"; if it is large here it stays large, as done |
| ends the match this page has in match mode or on its draw | shows it large, as done |
| deletes the match this page has large, in match mode or on its draw | shows all the matches |

#### Scenario: a match deleted elsewhere
- **GIVEN** an Assistant's tablet shows "Pools #2" in match mode
- **WHEN** the Head TO deletes "Pools #2" on a laptop
- **THEN** the tablet shows Bumble Bee Brawl's page, without "Pools #2"

### Requirement: TDRAW-026 Two people can change one match at the same time
When two people change the same match at the same time, both MUST see the same match a moment later, as the table
says, and what one of them does MUST NOT take back what the other has done.

| At the same time | What holds |
|---|---|
| each marks another chart | both marks |
| both mark the same chart | the later mark |
| one takes a step back in match mode | that person's own last step is taken back, and what the other did since stays, on the same chart too |
| one marks a chart while the other draws another in its place | the new chart, without a mark |
| both draw the cards, or both edit the name | the later one |
| one marks a chart while the other ends or deletes the match | the match is done or gone, and the mark is not made |

#### Scenario: a step back next to somebody else's veto
- **GIVEN** in "Teams #1" PlayerOne vetoed Chimera on one phone, and PlayerTwo then Gargoyle on another
- **WHEN** PlayerOne presses the arrow
- **THEN** Chimera is not vetoed any more on either phone
- **AND** Gargoyle still is

### Requirement: TDRAW-027 A page that lost its connection catches up
A page whose live connection was down (see PAGE-005, LIB-014) MUST show the matches as they are now as soon as it is
back, without a reload and with its steps back still there. A page that is loaded again MUST open where it was: on the
same match, and for the staff also in match mode or on the match's draw, with the marks as they were saved and no
steps back.

#### Scenario: a phone in a hall with poor reception
- **GIVEN** PlayerTwo's phone has "Teams #1" in match mode without a connection, and PlayerOne vetoes Gargoyle in it
- **WHEN** the phone's connection comes back
- **THEN** Gargoyle is vetoed on it too, and it is still in match mode

#### Scenario: a reload in match mode
- **GIVEN** PlayerTwo's phone has "Teams #1" in match mode, with one chart protected and one vetoed
- **WHEN** they reload the page
- **THEN** "Teams #1" is in match mode again, with both marks
- **AND** there is no step to take back

### Requirement: TDRAW-028 Share is about what the page shows
Share MUST open the page's own address as a link with a Copy button and as a code to scan, with "Watch on your phone"
under it: the tournament's, or the large match's, with that name over the window's title. Copy MUST say "Link copied".

#### Scenario: a code for one match
- **GIVEN** "Quarterfinals #1" is large on a TO's laptop
- **WHEN** they press Share, and PlayerSix scans the code with their phone
- **THEN** the phone opens Bumble Bee Brawl's page with "Quarterfinals #1" large

### Requirement: TDRAW-006 The tournament's presets
A tournament's presets MUST be its own. Each MUST have a name no other of them has, letter case ignored, and, once its
draw is set, a plan (see DRAWPLAN-001) and the mix it was set on, and its row MUST say what it draws as PRESET-003
does, and its mix where that is not the one in view. There MUST be at most 30 of them (see TDRAW-016). A Head TO, a TO
and the maintainer MUST find them under Presets, in the order they were added but the usual rounds in the order they
are played, and MUST be able to change them as the table says. A match that is drawn MUST keep its cards and its own
draw, whatever becomes of its preset.

| What they do | What happens |
|---|---|
| press a name: first those of their own presets on the mix in view (see PRESET-001), then Pools, Top 32, Top 16, Top 8, Quarterfinals, Semifinals and Finals | one of their own comes along as a copy, with its draw and its mix; a round is a name that waits for its draw. A name the tournament has is not offered |
| type a name under New preset and press Add | the same; for a name the tournament has already, its row is shown and nothing is added |
| press a preset, or Set the draw on one that waits | its draw opens (see TDRAW-031) |
| delete a preset | one that has a draw asks "Delete {0}?" with its name first; one that waits for its draw goes at once |
| press Save as preset on a match's draw (see TDRAW-024) | the match's buckets and rules are a preset of the tournament under the name given, in place of one that had it |

#### Scenario: a preset of one's own
- **GIVEN** PlayerThree, a TO, has a preset of their own, "Warm-up", that draws 5 cards
- **WHEN** they press "Warm-up" among the names, and later change their own to 7 cards
- **THEN** the tournament's "Warm-up" draws 5 cards

#### Scenario: a preset that goes after its match was drawn
- **GIVEN** "Pools #1" was drawn from the preset "Pools"
- **WHEN** a TO deletes "Pools"
- **THEN** "Pools #1" keeps its name, its cards and its marks

### Requirement: TDRAW-030 Before the first match, the presets are the page
While a tournament has no match, a Head TO, a TO and the maintainer MUST see its presets on the page itself, in place
of "No matches yet", with New match beside them. From its first match on they MUST find the same list in a window
behind Presets, which stands in the page's head from 700 pixels wide and below that in its menu, which is there while
no match is large.

#### Scenario: the evening before
- **GIVEN** PlayerOne has just made Bumble Bee Brawl and has one preset of their own, "Warm-up"
- **WHEN** its page opens
- **THEN** it offers "Warm-up" and then the seven usual rounds, each to be added with a press
- **AND** it says nowhere that there are no matches

### Requirement: TDRAW-031 A preset's draw is set on a page of its own, and is only a try until Save
A preset MUST open as a draw on the Chart Randomizer (see RAND-020), under its name, with Save and "The cards here are
only a try.", on the mix it was set on, or on the mix in view while it waits for its draw. Cards dealt there MUST be
no match and nobody's own draw, and MUST NOT be seen by anyone else, so One more, Add a chart and the dots on a card
are not offered there. Save MUST make the buckets and rules on the page the preset's and lead back to where the preset
was opened; whoever leaves with a change that is not saved, by the page's way back or the browser's, MUST be told
"{0} isn't saved", with a Save that still saves it. Rename, in the page's menu, MUST refuse a name that another preset
of the tournament has, with "A preset with this name already exists.".

#### Scenario: Back instead of Save
- **GIVEN** the preset "Quarterfinals" draws 7 cards, and PlayerThree, a TO, has set it to 5 and not pressed Save
- **WHEN** they press Back in their browser
- **THEN** the tournament's page says "Quarterfinals isn't saved" and offers Save
- **AND** "Quarterfinals" draws 7 cards for as long as nobody presses it

### Requirement: TDRAW-014 Push to Discord
The Head TO or the maintainer sets the Discord channel a tournament's matches are pushed to (see TOURN-007), and its
staff push them there. Where a tournament has a channel, Push to Discord MUST be in the menu of a match that is large,
active or done, and pressing it MUST post the match's card (see TDRAW-015) to the channel, as a new post each time,
and say "Draw pushed to Discord", whether or not Discord took the post (see BOT-022). Where it has none, Push to
Discord MUST NOT be offered, and a player's own draw MUST NOT be pushed. A channel that is set or cleared MUST show at
once on the page it was done on, and on every other open page once that is loaded again.

| Case | What happens |
|---|---|
| The channel was cleared since the page opened | "No Discord channel is configured for this tournament."; nothing is posted |
| The match was deleted since the page showed it | "This draw no longer exists."; nothing is posted |

#### Scenario: pushing the draft
- **GIVEN** Bumble Bee Brawl has a Discord channel, and "Quarterfinals #1" is large on an Assistant's page
- **WHEN** they pick Push to Discord from its menu
- **THEN** the channel receives the card of "Quarterfinals #1"
- **AND** the page says "Draw pushed to Discord"

### Requirement: TDRAW-015 The tournament draw card
The card MUST name the tournament and the match and wear the match's mix's accent color, as the table says, written in
English whatever the language and rendered as every card is (see BOT-017, BOT-018, BOT-019 and BOT-020). A card whose
chart is not in the match's mix's catalog MUST be left out, and one that was vetoed and cleared counts as vetoed. A
name, and who is playing, MUST NOT notify anybody on Discord, whatever is typed there.

| Part | What it holds |
|---|---|
| Header | a trophy and the tournament's name, small, above the match's name, and under it who is playing, when somebody wrote it |
| One part per card not vetoed, in the match's order | the card's number, its difficulty and its song's name in bold, "· 🛡️ HELD" when it is protected, and the song's jacket |
| When any card is vetoed | a divider, then "VETOED", small, above each vetoed card's difficulty and its song's name struck through, with no jacket |
| Last | a divider, then "{to play} to play · {vetoed} vetoed · {held} held" |
| Footer | the mix's logo, its name and "· Chart Randomizer" |
| Button | "Spectate live", opening the match (see TDRAW-021) |

#### Scenario: a draft with a veto and a protect
- **GIVEN** in "Quarterfinals #1", PlayerThree vs PlayerFour, District 1 S17 is card 1
- **AND** card 2 is Achluoias D24, vetoed, and card 3 is Gargoyle S19, protected
- **WHEN** it is pushed to Discord
- **THEN** the card names "PlayerThree vs PlayerFour" under "Quarterfinals #1"
- **AND** it lists card 1 and card 3, card 3 marked HELD, with Achluoias struck through under VETOED
- **AND** its last line reads "2 to play · 1 vetoed · 1 held"

### Requirement: TDRAW-016 What a refused change says
When a change to a tournament's matches or presets is refused, everything MUST stay as it was and the page MUST show
the reason as a warning, in English in every locale, as the table says. A page whose reader has lost their role MUST
take the staff's buttons away with it.

| Refused because | The warning |
|---|---|
| The person holds no role on the tournament | "User is not authorized to operate this tournament's draws." |
| The person is not a Head TO, a TO or the maintainer, for Delete match | "User is not authorized to delete this tournament's matches." |
| The person is not a Head TO, a TO or the maintainer, for a change to a preset | "User is not authorized to manage this tournament's randomizer settings." |
| The match no longer exists | "This draw no longer exists." |
| The tournament has 30 presets, and this would be one more | "A tournament has 30 presets at most." |

#### Scenario: a role removed mid-event
- **GIVEN** PlayerFive's Assistant role on Bumble Bee Brawl was removed while their phone had its page open
- **WHEN** they press a preset in New match
- **THEN** the page warns "User is not authorized to operate this tournament's draws."
- **AND** no match is made, and New match is gone from their page
