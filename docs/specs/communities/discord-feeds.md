---
prefix: FEEDS
claims:
  discord: [/piu register community, /piu register weekly, /piu register daily, /piu register official, /piu unregister, /piu feeds, community channel added notice, community channel removed notice, feed registered notice, Weekly Charts feed post, Daily Step feed post]
---
# Discord feeds - registering a channel, and the Weekly Charts and Daily Step posts

## Purpose

A Discord channel opts in to what the PIU Scores bot posts there: a community's notifications, or a mix's Weekly
Charts, Daily Step or Official Leaderboards feed, each in a language of the channel's choosing. Someone who can
manage the channel registers it with `/piu register`, ends a registration with `/piu unregister`, and anyone in the
channel can see what it holds with `/piu feeds`. This spec says who may register a channel, what each command saves
and replies, which channels receive which posts and in which language, and what the Weekly Charts and Daily Step
posts carry when a board rotates. Adding the bot to a server is the Communities directory's (see CMTY-016), the
Official Leaderboards digest is its own spec's (see OFFICIAL-019), a community's session cards and titles cards are
the session cards spec's (see CARD-001, CARD-019), and how a post renders on Discord and how the bot answers a
command in general are the bot's (see BOT-004, BOT-017). What Discord itself does is not described here.

## Requirements

### Requirement: FEEDS-001 What a channel can register for
`/piu register` MUST offer the four registrations below, each run in the channel it registers; a channel MUST be able
to hold any number of registrations, at most one for each feed and mix and one for each community. The mix MUST be
one of the mixes the table gives the command, and the language one of the nine languages (see LANG-001), offered by
its own name, with English when it is left out. Every reply to `/piu register`, `/piu unregister` and `/piu feeds` is
seen only by the person who ran it (see BOT-004), and nothing but the notices this spec names MUST be posted for the
whole channel.

| Command | Options | Its mixes | The channel receives |
|---|---|---|---|
| `/piu register community` | `name` or `invite-code`, and `language` | - | the community's notifications (FEEDS-010) |
| `/piu register weekly` | `mix`, required, and `language` | Phoenix, Phoenix 2, Rise, Rise Arcade | the Weekly Charts feed of that mix (FEEDS-011) |
| `/piu register daily` | `mix`, required, and `language` | Phoenix, Phoenix 2, Rise, Rise Arcade | the Daily Step feed of that mix (FEEDS-014) |
| `/piu register official` | `mix`, required, and `language` | Phoenix, Phoenix 2 | the Official Leaderboards digest of that mix (see OFFICIAL-019) |

#### Scenario: two feeds in one channel
- **GIVEN** a channel holds the Phoenix 2 Weekly Charts feed
- **WHEN** someone who may register it runs `/piu register daily` with `mix` Phoenix 2
- **THEN** the channel holds both the Weekly Charts and the Daily Step feeds of Phoenix 2

#### Scenario: a Rise Arcade weekly feed
- **GIVEN** PlayerThree holds Manage Channels and the bot can post in the channel
- **WHEN** they run `/piu register weekly` with `mix` Rise Arcade
- **THEN** the channel holds the Rise Arcade Weekly Charts feed

#### Scenario: the official digest keeps its two mixes
- **GIVEN** PlayerThree holds Manage Channels in the channel
- **WHEN** they open the `mix` choices of `/piu register official`
- **THEN** the choices are Phoenix and Phoenix 2 alone

### Requirement: FEEDS-002 Who may register a channel
A registration MUST be refused, saving nothing, unless the person running it can manage channels in that channel
and the bot can view the channel and send messages in it; the checks MUST run in the order below. `/piu unregister`
MUST need the same Manage Channels permission and nothing of the bot, and `/piu feeds` MUST answer anyone in the
channel.

| Check, in order | Refused with |
|---|---|
| the person running it holds Manage Channels in the channel (never true outside a server) | "You need the Manage Channels permission in this server to do that." |
| the bot holds View Channel and Send Messages in the channel | "I can't post in this channel yet — give me the View Channel and Send Messages permissions here, then run the command again." |

#### Scenario: the bot cannot post yet
- **GIVEN** PlayerOne holds Manage Channels in a channel where the bot lacks Send Messages
- **WHEN** they run `/piu register weekly` with `mix` Phoenix 2
- **THEN** the reply asks for the View Channel and Send Messages permissions
- **AND** the channel holds no Weekly Charts feed

### Requirement: FEEDS-003 Registering a feed
A feed registration that passes FEEDS-002 MUST be saved, then MUST post the feed registered notice in the channel
in the registration's language, "{emoji} This channel now receives **{feed} — {mix}**. {line}", and MUST reply
"Done — this channel now receives {feed} for {mix}." in the language of the person who ran it.

| Feed | Emoji | Line |
|---|---|---|
| Weekly Charts | 📅 | "Results and the new lineup post when the board rotates each Monday." |
| Daily Step | ☀️ | "Yesterday's board and today's chart post each day." |
| Official Leaderboards | 🌍 | "The digest posts after the weekly Sunday sweep." |

#### Scenario: registering the Daily Step in Korean
- **GIVEN** PlayerTwo holds Manage Channels and the bot can post in the channel
- **WHEN** they run `/piu register daily` with `mix` Phoenix and `language` 한국어
- **THEN** the channel holds the Phoenix Daily Step feed in Korean
- **AND** the notice posted in the channel is written in Korean

### Requirement: FEEDS-004 Registering the same feed again changes only its language
Registering a feed and mix the channel already holds MUST NOT add a second registration; it MUST replace the
registration's language with the one given - English when none is - and MUST post the notice and reply of FEEDS-003
again.

#### Scenario: back to English
- **GIVEN** a channel holds the Phoenix 2 Weekly Charts feed in Français
- **WHEN** someone who may register it runs `/piu register weekly` with `mix` Phoenix 2 and no `language`
- **THEN** the channel holds one Phoenix 2 Weekly Charts feed, in English

### Requirement: FEEDS-005 Registering for a community
A channel MUST subscribe to a community only through `/piu register community`, run in that channel by someone who
can manage the server's channels, in a channel the bot can post to (FEEDS-002); it MUST name a public community, or
give a valid invite code, which a private or code-gated community requires. When an invite code is given it MUST
decide the community whatever `name` says, and a code is valid through its expiry date (see CMTY-010). A
registration MUST end only by `/piu unregister` in that channel (FEEDS-007), or with the community itself (see
MEMBERS-015). Registering the channel again for the same community MUST replace its language.

| Given | The reply | Then |
|---|---|---|
| neither a name nor a code shaped like one | "Give a community name or an invite code." | nothing saved |
| a name no community has, or a code no community holds | "That community wasn't found, or the invite code is wrong." | nothing saved |
| a private or code-gated community, without a valid code of its own | "That community wasn't found, or the invite code is wrong." | nothing saved |
| a public community, by name or by a code of its own; any other community, by a valid code of its own | "Done — this channel is registered for that community." | saved, and the community channel added notice posted in the registration's language: "This channel was updated to receive notifications for the {community} community in PIU Scores!" |

#### Scenario: an expired code
- **GIVEN** Example Crew is "Invite Required" and its only code expired yesterday
- **WHEN** someone who may register the channel runs `/piu register community` with that code
- **THEN** the reply is "That community wasn't found, or the invite code is wrong."
- **AND** the channel is not registered for Example Crew

### Requirement: FEEDS-006 The community name suggestions
While `name` is typed, `/piu register community` MUST suggest, by name A to Z and at most 25, the communities that
are "Public" or "Invite Required" and have at least one member, whose name contains what is typed in any letter case;
a "Private" community MUST NOT be suggested.

#### Scenario: typing part of a name
- **GIVEN** the public communities Example Crew and Sample Club, and the private community Example Friends
- **WHEN** someone types "exam" into `name`
- **THEN** the only suggestion is Example Crew

### Requirement: FEEDS-007 Unregistering
`/piu unregister` MUST take one of the channel's registrations from its suggestions - the channel's feeds as "{feed}
— {mix}" and then its communities as "Community — {community}", at most 25, written in English - and MUST act as
the table says. Ending a feed MUST post nothing in the channel.

| Picked | The reply | Then |
|---|---|---|
| a feed the channel holds | "Removed {feed} for {mix} from this channel." | the feed is ended |
| a feed the channel does not hold | "That feed wasn't registered here." | nothing changes |
| a community the channel is registered for | "Removed the {community} community feed from this channel." | the registration is ended, and the community channel removed notice posted in the language it was registered in: "This channel no longer receives notifications for the {community} community in PIU Scores" |
| an existing community the channel is not registered for | the same reply | nothing changes, and the same notice is posted, in English |
| a community name no community has | "That community registration wasn't found." | nothing changes |
| anything else | "Pick a registration to remove from the list." | nothing changes |

#### Scenario: ending a community registration
- **GIVEN** a channel is registered for Example Crew in 日本語
- **WHEN** someone who may register it picks "Community — Example Crew" in `/piu unregister`
- **THEN** the channel is no longer registered for Example Crew
- **AND** the notice in the channel is written in Japanese

### Requirement: FEEDS-008 `/piu feeds` lists the channel's registrations
`/piu feeds` MUST answer with a card headed "This channel receives", one line per registration - the feeds first, by
feed (Weekly Charts, Daily Step, Official Leaderboards) and then mix (Phoenix, Phoenix 2, Rise, Rise Arcade), as
"{emoji} {feed} — **{mix}**", then the communities as "👥 Community — **{community}**" - each line ending
" · {language}" in the language's own name when the registration chose one, and closing
"Remove one with /piu unregister". A channel with no registration MUST be answered
"This channel isn't registered for anything yet. Use /piu register to add a feed."

#### Scenario: a channel with a feed and a community
- **GIVEN** a channel holds the Phoenix 2 Daily Step feed in Português and is registered for Example Crew with no language
- **WHEN** anyone in it runs `/piu feeds`
- **THEN** the card lists "☀️ Daily Step — **Phoenix 2** · Português" and then "👥 Community — **Example Crew**"

### Requirement: FEEDS-009 The language each post is written in
Each post MUST be written in the language the table names for it, while chart, song, player and community names
stay as they are. The board behind a feed post MUST be read once for all its channels, and only each channel's
community labels (see FEEDS-015) and the writing MUST repeat per channel.

| Post | Its language |
|---|---|
| a Weekly Charts, Daily Step or Official Leaderboards feed post | the feed registration's language, or English |
| a community notification (FEEDS-010) | the channel's registration language, else the community's default notification language (see MEMBERS-013), else English |
| the feed registered notice and the community channel added notice | the language just registered, or English |
| the community channel removed notice | the language the channel had registered, or English |
| a reply to the person who ran the command | as BOT-007 says |

#### Scenario: a community default fills in
- **GIVEN** a channel registered for Example Crew with no language, and Example Crew's default notification language is 日本語
- **WHEN** a member's session card is posted
- **THEN** the channel's card is written in Japanese

### Requirement: FEEDS-010 Which channels receive a community's notifications
A public player's community notifications - their session cards and titles cards (see CARD-001, CARD-019) - MUST go to
every channel registered for any community the player is a member of, a ban excepted, with no choice of which kinds a
channel receives. A private player's MUST go to no big region's and no state's channel. A channel reached through two of
the player's communities MUST receive each notification once, in the language of one of those registrations.

#### Scenario: one channel, two communities
- **GIVEN** a channel is registered for both Example Crew and Sample Club, and PlayerThree is a member of both
- **WHEN** PlayerThree's session card is posted
- **THEN** the channel receives it once

#### Scenario: a private player's session
- **GIVEN** PlayerFour is private and lives in Peru, and Latin America has a registered channel
- **WHEN** PlayerFour's import passes 30 charts
- **THEN** Latin America's channel receives nothing of it

### Requirement: FEEDS-011 The Weekly Charts feed posts when the board rotates
When Weekly Charts announces a rotation for a mix (see WEEKLY-019), every channel holding that mix's Weekly Charts
feed MUST receive the results cards (FEEDS-012) and then the lineup card (FEEDS-013). The results MUST be those of the
most recent finished week that kept any entry, and when no week has kept one nothing MUST be posted, the lineup card
included.

#### Scenario: a rotation after a week with entries
- **GIVEN** two channels hold the Phoenix 2 Weekly Charts feed, and the finished week kept entries on three charts
- **WHEN** the Phoenix 2 board rotates
- **THEN** each channel receives three results cards and then the lineup card

### Requirement: FEEDS-012 The results cards
The results cards MUST cover the five charts of that week with the most entries, most first, one card each, listing
each chart's top ten as the chart's card places them (see WEEKLY-009), with rows as FEEDS-015 says. Each card MUST be
headed "Weekly Charts — final board" beside the song's jacket, with the mix tag (FEEDS-015), the song, its difficulty
and "{n} players · week of {date}" under it - {n} the chart's entries and {date} the day the week was kept, as that
language writes a month and day - and MUST end, after the mix's logo, "Card {i} of {count} · {mix} · PIU Scores", the
last card ending "Card {i} of {count} · {m} more charts had entries" instead when more charts had entries.

#### Scenario: seven charts had entries
- **GIVEN** the finished Phoenix week kept entries on seven charts
- **WHEN** the Weekly Charts feed posts
- **THEN** five results cards are posted
- **AND** the fifth ends "Card 5 of 5 · 2 more charts had entries"

### Requirement: FEEDS-013 The lineup card
The lineup card MUST be headed "This week's charts" over the mix tag and "one per level bucket", and MUST list the
new board's charts co-op first, then by level, lowest first, a level's doubles - the charts of the type that fills the
mix's Doubles folder (see RATING-003), half-doubles on Rise - after its other charts, each its difficulty and its
song's name linked to its id address (see CPAGE-005) and followed by its video link (see VIDEO-005); with no chart it
MUST say "The new board is being drawn." It MUST end "{mix} · resets Monday midnight ET" with a "Weekly Charts" button
opening `/WeeklyCharts`.

#### Scenario: a new board
- **GIVEN** the new Phoenix 2 board holds an S22, a D22, an S18 and a 2-player co-op chart
- **WHEN** the lineup card posts
- **THEN** it lists the co-op chart, the S18, the S22 and then the D22

#### Scenario: a new Rise board
- **GIVEN** the new Rise board holds an HD22, an S22 and an S18
- **WHEN** the lineup card posts
- **THEN** it lists the S18, the S22 and then the HD22

### Requirement: FEEDS-014 The Daily Step feed posts one card a day
When the Daily Step announces a rotation for a mix (see DAILY-013), every channel holding that mix's Daily Step
feed MUST receive one card, headed "Daily Step" over the mix tag and "yesterday's board settled", holding the parts
below that apply, and ending "{mix} · resets midnight ET" with a "Daily Step board" button opening the site's home
page; the card MUST be posted even when neither part applies.

| Part | Shown when | What it holds |
|---|---|---|
| Yesterday | the finished board had placements | "Yesterday — {song} {difficulty}", with " · 🕯 Limbo (lowest passing won)" after a Limbo Day, then its top ten in place order (see DAILY-005), rows as FEEDS-015 says |
| Today | the mix has a board today | "Today — {song} {difficulty}", the song linked to its id address (see CPAGE-005), under it "🕯 **Limbo Day** — lowest passing score wins. No breaking." on a Limbo Day and "Highest score wins." otherwise, with the song's jacket |

#### Scenario: a Limbo Day follows a normal day
- **GIVEN** yesterday's Phoenix 2 board had placements and today is Limbo Day
- **WHEN** the Daily Step feed posts
- **THEN** the card shows yesterday's places and today's chart under "**Limbo Day** — lowest passing score wins. No breaking."

### Requirement: FEEDS-015 What a feed row shows
Each row of a results card and of the Daily Step card MUST read its place, a public player's name, the score as a whole
number, digit-grouped in the server's own number format whatever the channel's language, its letter grade on the mix's
ladder (see PSCALC-002), marked broken when it is, and its plate when it has one - the grade and plate drawn in the
mix's own marks, Rise's letters and marks on Rise (see BOT-018) - followed by "({community})" when the player is a
member of a community the channel is registered for other than a place (see PLACE-001), one such community naming the
row; a player PIU Scores cannot find MUST be named "Player". A post's mix tag MUST be "[{mix}] " before the subtitle on
every mix but Phoenix, which has none.

#### Scenario: a clubmate's row
- **GIVEN** a channel holds the Phoenix 2 Daily Step feed and is registered for Example Crew, and PlayerFour, a member, placed 1st yesterday with 990,000
- **WHEN** the Daily Step feed posts
- **THEN** PlayerFour's row ends "(Example Crew)"

#### Scenario: a Rise row
- **GIVEN** a channel holds the Rise Daily Step feed, and PlayerFive placed 1st yesterday with a 991,000 Full Combo
- **WHEN** the Daily Step feed posts
- **THEN** PlayerFive's row shows Rise's SSS and Rise's Full Combo mark

### Requirement: FEEDS-016 A channel that cannot be reached is skipped
A post or notice that a channel cannot receive - the channel is gone, or the bot cannot post there - is passed over
for that channel alone, as BOT-022 says; it MUST NOT be sent again, and the channel's registration MUST stay as it
was.

#### Scenario: one channel lost the bot
- **GIVEN** two channels hold the Phoenix Daily Step feed, and the bot was removed from the first one's server
- **WHEN** the Daily Step feed posts
- **THEN** the second channel receives the card
- **AND** both registrations remain
