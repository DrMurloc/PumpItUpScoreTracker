# ADR-004: Recaps

Status: accepted, 23 December 2026. It guides this work only.

## Context

The first recap, Your Phoenix Story, was built for one mix and one moment, and none of it can be used again: 1,562 stored recaps in one shape, and a version number that blanks them all when it changes. The next one tells everybody's 2026 on every mix. After it a season may want one each quarter, probably with more standings and fewer jokes. Nobody knows yet what it will say.

- A recap reads nearly everything about a player, and compares it with everybody.
- One SQL statement costs about 30 ms in production, so a page can't work any of it out.
- About 1,150 people have something to tell. On the first one's opening day 99 people imported, 12 of them in the busiest hour.

## Decisions

**D1. A new vertical, `Recaps`.** It reads through Domain's ports and nobody reads it. Its one link is PlayerProgress's contracts, for the event that says a player's plays, ratings and titles are saved.

**D2. What doesn't change from one recap to the next is shared; what a recap says is written new each time.** Shared: the list of recaps, storage, when it runs, names, "already said", ranking, and in Web the frame, the drawn parts, the script and the share picture. New each time: the rules, the slides, the words, the look. There's no rules engine and no table of rules. A badge is a name, a bar and a function.

**D3. A recap is one line in `RecapEditions`:** its key (`2026`), the time it covers, its mixes, when it's final, and its toggle. 2026 ends at 05:00 UTC on 1 January, when Fall 2026 does.

**D4. Three tables, for every recap to come.**

| Table | Holds |
|---|---|
| `Recap`, one row per recap and player | `Summary`: what other people's pages show of them (type, year, things held, one story). `Deck`: their slides as numbers and ids. `WorkedOutAt` |
| `RecapPart`, one row per recap and player with scores | what everybody else is compared with: their best passes, their year's runs, and how much they stand out, compressed, about 22 KB. It comes from their own plays alone. `MadeBy`: which rules made it, or 0 when it has to be made anew. It's saved with the recap in one save, and no page reads it. Once the recap is final the rows are deleted |
| `RecapEdition`, one row per recap | what every deck shows alike: the flag and community boards, how many hold each thing |

**D5. Names and sentences are never stored.** People are ids, and the page names whoever this viewer may see today (VISIBLE-002). A Private community is there for its members alone (CMTY-006), and it can turn private at any time, also after the recap is final. So what's kept says what comes from which community, and whoever opens a recap gets it without the ones they can't read that day. The words are in the slides, through `L[...]`, where the language test finds them.

**D6. A recap is filled once, slowly, and events keep it up to date.** The first version worked everybody out in one daily run: it held everybody's plays at once, and a restart lost all of it.

- **Who's behind is one question,** asked at each start: scores newer than the part, no part, or one that has to be made anew, because other rules made it or its player has undone an import or deleted something since. The site takes five players, saves them, and publishes the next step. So a restart goes on where it was, and a release that raises `RulesOf2026.Making` has everybody worked out again without anybody setting it off.
- **After that a player follows their own events:** an import, its undo, deleted scores, a purge, and opening their own recap when it's more than a day old. They go before whoever is left. Anybody else's visit works nothing out.
- **Everybody is compared with the parts,** kept in memory and read back after a start. A new part takes the old one's place, and nobody else's plays are read for it.
- **Nobody is compared with half of the players.** While more than one in fifty have no part that can be read, no recap is worked out.
- **All of it stands in one line,** one after another. The page only reads.

**D7. A type stays while the badge behind it still holds, and a kind of year while it's still true.** Otherwise about 10 of 640 people would wake up to a different type each day without having played. Over three weeks of December, types that change fall from 41 of 117 people to 23 with this, and kinds of year from 23 to 4. The first time through after a release that changes the rules starts fresh.

**D8. From noon UTC on 1 February it's final.** Everybody is worked out one last time, the parts are deleted, and after that only deletions reach a recap. Its slides, records and pictures stay in the code, so it keeps opening; its rules can go. A test draws saved decks with made-up ids.

**D9. A second account on the same card gets a recap, but isn't counted in anybody else's.** There are 24 such pairs. Otherwise people dance with themselves. Who is the same person, and who danced together, is read from official imports alone.

**D10. The page arrives finished,** outside the app's shell, like `/Welcome`: one static page per recap and a small script for motion, sheets and title sizes. On a slow phone the first slide showed after 2.5 seconds; as a live page, after 8.2.

## How it stays hidden

The toggle is `Recap2026`. While it's off for somebody, the page is Not Found, every link leads to Your Phoenix Story, and the share picture answers nothing. While it's on, they lead to the new one. The tables fill from the first deploy.

**Your Phoenix Story** goes in the pull request after Live: its page, its rules and their tests, about 1,850 lines. Its address then leads to the same player's 2026.

## What changes in the database

Three new tables. The two about a player are cleared with the account. Once the new recap is Live, the old ones move to `archive` with their table, as they are. Nothing is deleted.

## What it costs

- What a recap says about others is as old as the recap. Two people's can count a badge's holders differently until each is worked out again.
- Somebody who first imports after 1 February has no 2026. They get a page that says it's closed.
- Every new recap still needs its rules read by people. Code caught five of the eight kinds of mistake in the prototype.

## What the next recap then takes

A line in three lists, one folder of rules, one of slides, a stylesheet, its words in nine languages, a spec and tests. No new table, job, event or page. Tried on real rows: a made-up Winter 2027 with standings took 128 lines of rules.
