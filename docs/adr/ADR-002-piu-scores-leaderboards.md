# ADR-002: The PIU Scores Leaderboards

Status: accepted, 22 December 2026. It guides this work only.

## Context

The section ranks every player on up to ten boards and a dozen numbers per mix, and one page can show a player's place on all of them.

- Eight of those boards rank a figure that's already on the player's row of ratings. The rest is stored nowhere: the Weekly Charts and Daily Step sums, Chart #1s and nearly every number.
- One SQL statement costs about 30 ms in production, so a page can't ask once per board, or read everyone's plays.
- It replaces World's board and Hardmode's, which show today's ratings and never a copy.
- Seasons will want the same boards for each season.

## Decisions

**D1. A new vertical, `Leaderboards`.** It ranks, and it keeps the numbers nobody else keeps. It reads through Domain's ports and listens to Domain's events. Its one link to another vertical is Catalog's contracts, for how many of a chart's notes are hold ticks. PlayerProgress has that link already.

**D2. What's already stored isn't copied.** PUMBILITY, Completion, Hardmode, CO-OP and Charts Passed are read from the row of ratings, so a board and a player's page can't drift apart. Completion needs nothing new: it's Total Rating less CO-OP Rating (RATING-007). September's plan copied every board into one table; this drops that.

**D3. One new table, `PlayerNumber`, holds the rest,** the facts only a player's page shows included. A row is a mix, a number, a player, a value, how many weeks, days or plays are behind it, and the chart when it belongs to one. A second figure a page shows is a row of its own, with no board: co-op passes, which the ratings row counts in with the rest; the plays that have judgments; the estimate of steps; a streak's lowest and highest level; the best week; and for Chart #1s the charts played and the charts that count. Biggest Day keeps its date as the value and its plays as the count.

**D4. A number is never added to.** When something changes for a player, all their numbers on that mix are worked out again from what's stored, by one function that touches no database. An undo, a late import, a message that arrives twice and a corrected song length then need nothing special. It's cheap: the busiest player had 1,120 plays in Phoenix 2's first two months.

**D5. That happens once a player has been quiet for 30 seconds** after scores, plays or a Weekly Charts or Daily Step entry were saved. A play that beats nothing and an entry that changes no place aren't announced today, so ScoreLedger and WeeklyChallenge each get one new event, sent after the save or the delete. At 05:20 UTC, when both boards have turned, `rebuild-leaderboards` works everyone out again, because a message in flight dies with the process.

**D6. Arrows compare with a second table, `LeaderboardMonday`:** what every board with arrows said on Monday, rewritten by that job each week. It keeps values, not places, so nobody's arrow moves when somebody goes private.

**D7. A mix is read whole, in five statements, or two on an older mix, and kept for a minute.** Places, rivals, communities and Climbing This Week are worked out from it in memory. Private players are in it, and are taken out last for whoever may not see them (VISIBLE-002).

**D8. ScoreLedger says what a play is:** something an import or a tool brought in since 30 July, with a time of its own. What's counted from judgments starts on 17 July, when those were first kept. The official site's older list gives scores no date, so they're saved at the time of the import. Those rank, but they aren't plays: a first import would otherwise read as a thousand plays in one day. Nothing stored marks such a score, so it's told from what is. A row an official import kept is a play when it has judgments, is a stage break, or happened before its stored session started; a row a tool sent is one too, unless it was read off Rise's song list, which has only the time it was read; nothing else is. That also leaves out a dated score that had to be kept at the time of the save (HISTORY-002), on purpose: its time is wrong.

**D9. Finished Weekly Charts and Daily Step boards keep how each entry was recorded.** One new column each, empty for every board before it.

**D10. The pages arrive finished,** as Weekly Charts does: plain HTML with the board already in the first response, and the board, the chips, the search and the page in the address. The search runs on Enter, because the page holds only 50 rows. Opening a row and a chart's details use the live connection, and so does the tab's title: `<PageTitle>` does nothing on a finished page. No page gets a head in `StaticHeadResolver` while it's hidden, because that would name the section to people who get Not Found. The test that lists the site's live pages says that list only gets shorter.

## How it stays hidden

The toggle is `Leaderboards`. While it's off for somebody, the pages are Not Found, the menu and the two cards aren't there, and World's and Hardmode's boards stay where they are. While it's on, those two addresses lead to the section. Their old code goes when the toggle does. The tables fill from the first deploy. Nothing goes to Discord, to webhooks or into the API.

## What changes in the database

Two new tables and two new columns. Nothing that exists is changed or deleted, so to undo it is to stop reading them. A deleted account takes its rows with it. There's no season column yet: Seasons adds one when it has a use for it.

## What it costs

- A board can be a minute behind. After a lost message, a number waits for 05:20.
- Chart #1s is counted again for the whole mix each time, because your score can take somebody else's #1. It's one statement, and Rise had 13 public players in October.
- The shared read of finished Weekly Charts entries has to start carrying their plate, which Phoenix 2 needs for the price.
