# ADR-006: The community map

Status: proposed, 26 December 2026. The owner said yes to the plan; these are its words. It guides this work only.

## Context

`/Communities` becomes a map on which every player is a light, and a community's page shows who played lately and what they reached. The United States get states, and the countries get big regions over them. The look is presentation. Four things aren't: where the numbers come from, the state, the big regions and states as communities, and guests.

## What was measured

Production, read-only, 26 December.

- **Everything the map needs is stored already.** 35 days of everybody, grouped by player and day, are 2,501 rows of `ScoreSession` (7 ms) and at most 16,153 of `PlayerMilestone` (91 ms). 3,677 memberships take 2 ms, 2,949 accounts 14 ms.
- **First imports would drown the week.** 20 of them made 306 of the 926 titles and 2,819 of the 11,738 new passes of seven days.
- **Two names clash.** "Europe" and "South Africa" are communities players made. The first is a big region's name, the second a country's.
- **Guests are real.** 173 players hold 284 memberships in countries they don't live in, 78 of them with no country at all.

## Decisions

**D1. No read model, no new table.** One picture of the last 35 days for each mix, worked out from three reads, the sessions, the milestones and everybody's memberships with their accounts, kept in memory for ten minutes and shared by everybody (`CacheKeys.Mix`, with an expiry). It holds ids, days and sums: never a name, and nothing that depends on who's looking. Everybody's place a week ago comes from it too: the PUMBILITY now, less the gain since. When production has ten times the players, this is the line to look at again. It isn't a read model as `docs/ARCHITECTURE.md` means it: nothing is stored, no job fills it, and when it fails the next visitor works it out again.

**D2. The viewer's part is worked out for the viewer.** Whose names they may read, their own places, what they're a guest of. VISIBLE-002 decides, as today. What reaches the browser about a player the viewer may not see is a light and nothing else: no id, no name, no link.

**D3. `Communities` puts it together.** Milestones come through a new query in `PlayerProgress`'s contracts, which it references already. Sessions come through a new read port in `Domain` that `ScoreLedger` fills, because `ScoreLedger` references `Communities` and a reference back would close a circle. No new project, package or reference.

**D4. A state is a column on the account,** nullable, two letters. It's saved together with the country in one command, and there's none without the United States as the country. `UserUpdatedEvent` carries it, and the country and state the account had before.

**D5. Big regions and states are ordinary communities,** rows in the two tables that exist, made and joined by the site as the countries are. `IsRegional` stays true for all of them, so every `!IsRegional` that keeps a private player's own page and the search closed goes on doing it. Their ranking and their members are open to their members, private players too, as a country's are today. What a place is, which big region a country lies in, and where it stands on the map come from one list in the code. A test holds every country the site offers against that list.

**D6. Home and guest are told apart in one spot.** Somebody lives in a place when their country or their state says so. Every other member is a guest. A move takes a player out of the places they lived in, which the event names, and out of nothing else. An event that names no earlier place (a merge, a lock) takes nobody out of anything.

**D7. Once it's Live, no player's community has a place's name, and until then nobody notices.** A migration does none of it: it runs minutes before the new version is up, and the old one would show the new places. Whenever the owner sets the toggle, to any state, `FeatureToggleHandler` publishes `FeatureStateSetEvent`, and `Communities` makes the big regions that are missing and puts everybody with a country into theirs. They're saved as "Europe (Region)", in nobody's way. On Live it then renames in one transaction: any community players made with a place's name gets " (Community)", today those are "Europe" and "South Africa", the saved picks of the home page's wins widget follow, because they hold names, and the places lose their " (Region)". Running it twice changes nothing, so a lost message is mended with Semi-Dark, then Live. From then on Create Community refuses the names of every place. Whether a name is a place's is the database's to say, in the renaming and in what's refused, because the database is what finds a community by its name. The new pages write a place's name from the list in the code (D5), so the owner sees "Europe" before the flip too.

**D8. The browser draws and moves the lights.** It gets the numbers once, when the page opens, and changes the stat, the day and the level by itself, without a trip to the server (UX guidelines, rule 12; ADR-003, D7). One canvas, drawn by the component library's scripts, and a script of the site's own for each of the two pages, with the words both write in a third. No package. The names and numbers on it are buttons in the page, so a keyboard and a screen reader have the whole map.

**D9. The look comes from the component library.** The parts it lacks are built there first, in a ticket of their own.

**D10. Nothing is different for players until the toggle `CommunityMap` is Live.** "I want zero changes to existing functionality until we flip to the new page. It all goes behind a toggle. Then we release. and we delete the old stuff and dead code." (the owner, 26 December). The old and the new pages stand side by side until then. Behind it are also the state's select on `/Setup` and on Account, leaving your old country when you move, the taken names, and the translators' corrections to live texts, which come last. The big regions come with the first press on the toggle, or with the first player who saves a country in one, and a state with its first player, so the owner can test with real ones, and until Live nothing that lists communities or finds one by name knows them, for anybody but the owner. After it has been Live for a while, the last pull request deletes today's pages and the toggle.

## Changes to stored data, and the way back

| Change | How to undo it |
|---|---|
| `User.State`, a new column, empty | drop it; nothing else reads it |
| five big regions, and about 1,000 accounts put in them, when the toggle is first set | delete the five communities and their memberships |
| at the flip, "Europe" and "South Africa" get " (Community)", in `Community` and in the saved picks, and the places lose " (Region)" | rename them back |
| states, made as players pick them | delete them |

## Not chosen

- **A table of daily numbers,** kept up by the bus: it would drift, and it saves a tenth of a second every ten minutes.
- **Big regions worked out from their countries, with no rows:** then their guests, rankings and feeds each need a way of their own.
- **A new kind beside `IsRegional`:** some 40 lines read it, and the one that forgets the new kind opens a private player's page.
